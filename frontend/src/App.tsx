import { useEffect, useMemo, useState } from 'react'
import { createApiClient } from './api/client'
import type { User } from './api/types'
import { AuthScreen } from './auth/AuthScreen'
import { Brand } from './components/Brand'
import { Workspace } from './tasks/Workspace'
import './App.css'

export default function App() {
  const [user, setUser] = useState<User | null>(null)
  const [phase, setPhase] = useState<'loading' | 'ready' | 'error'>('loading')
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [attempt, setAttempt] = useState(0)
  const api = useMemo(
    () =>
      createApiClient({
        onUnauthorized: () => {
          setUser(null)
          setNotice('Your session has expired. Sign in again.')
        },
      }),
    [],
  )
  useEffect(() => {
    const controller = new AbortController()
    api
      .session(controller.signal)
      .then((result) => {
        if (!controller.signal.aborted) {
          setUser(result)
          setPhase('ready')
        }
      })
      .catch((error) => {
        if (controller.signal.aborted) return
        setError(error instanceof Error ? error.message : 'Unable to load your workspace.')
        setPhase('error')
      })
    return () => controller.abort()
  }, [api, attempt])
  if (phase !== 'ready')
    return (
      <main className="session-screen">
        <Brand />
        {phase === 'loading' ? (
          <p className="session-loading" role="status">
            <span className="spinner" />
            Opening your workspace...
          </p>
        ) : (
          <section className="connection-error">
            <h1>Let us try that again.</h1>
            <p className="error-banner" role="alert">
              {error}
            </p>
            <button
              className="button primary"
              onClick={() => {
                setPhase('loading')
                setError('')
                setAttempt((value) => value + 1)
              }}
            >
              Try again
            </button>
          </section>
        )}
      </main>
    )
  if (!user)
    return (
      <AuthScreen
        api={api}
        notice={notice}
        onAuthenticated={(account) => {
          setUser(account)
          setNotice('')
        }}
      />
    )
  return (
    <Workspace
      key={user.id}
      api={api}
      user={user}
      onSignedOut={() => {
        setUser(null)
        setNotice('You have signed out.')
      }}
    />
  )
}
