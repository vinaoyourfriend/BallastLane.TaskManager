import { useEffect, useState } from 'react'
import { getHealth } from './api/health'
import './App.css'

function App() {
  const [status, setStatus] = useState('Connecting to API...')
  useEffect(() => {
    const controller = new AbortController()
    getHealth(controller.signal)
      .then(() => setStatus('API connected'))
      .catch(() => {
        if (!controller.signal.aborted) setStatus('API unavailable. Start the backend and retry.')
      })
    return () => controller.abort()
  }, [])

  return (
    <main>
      <p className="eyebrow">BALLAST LANE / TECHNICAL EXERCISE</p>
      <h1>A clear place for your tasks.</h1>
      <p className="intro">Task Manager is taking shape. This is the initial application shell.</p>
      <section className="status-card" aria-labelledby="status-title">
        <h2 id="status-title">Application status</h2>
        <p role="status">{status}</p>
        <p>Next: account registration, sign-in, and your task workspace.</p>
      </section>
    </main>
  )
}

export default App
