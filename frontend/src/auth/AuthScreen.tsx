import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { ApiError } from '../api/client'
import type { ApiClient, FieldErrors, User } from '../api/types'
import { Brand } from '../components/Brand'
import { Icon } from '../components/Icon'
import { FieldError } from '../components/FormFeedback'
import { submissionError, useErrorFocus } from '../forms'
import { validateCredentials } from './validation'

const authCopy = {
  register: {
    title: 'A fresh start.',
    description: 'Create your account and make room for your next step.',
    submitLabel: 'Create account',
    busyLabel: 'Creating account...',
    switchPrompt: 'Already have an account?',
    switchLabel: 'Back to sign in',
    passwordAutoComplete: 'new-password',
    passwordHintId: 'password-hint',
  },
  login: {
    title: 'Welcome back.',
    description: 'Sign in to pick up where you left off.',
    submitLabel: 'Sign in',
    busyLabel: 'Signing in...',
    switchPrompt: 'New around here?',
    switchLabel: 'Create an account',
    passwordAutoComplete: 'current-password',
    passwordHintId: '',
  },
} as const

export function AuthScreen({
  api,
  onAuthenticated,
  notice,
}: {
  api: ApiClient
  onAuthenticated: (user: User) => void
  notice: string
}) {
  const [registering, setRegistering] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<FieldErrors>({})
  const [message, setMessage] = useState('')
  const [success, setSuccess] = useState('')
  const [busy, setBusy] = useState(false)
  const form = useRef<HTMLFormElement>(null)
  useErrorFocus(errors, form)
  const copy = registering ? authCopy.register : authCopy.login

  function switchMode(value: boolean) {
    setRegistering(value)
    setErrors({})
    setMessage('')
    setSuccess('')
    setPassword('')
  }
  async function submit(event: FormEvent) {
    event.preventDefault()
    const input = { email: email.trim(), password }
    const invalid = validateCredentials(input, registering)
    setErrors(invalid)
    setMessage('')
    setSuccess('')
    if (Object.keys(invalid).length) {
      setMessage('Please check the highlighted fields.')
      return
    }
    setBusy(true)
    try {
      if (registering) {
        await api.register(input)
        setRegistering(false)
        setPassword('')
        setSuccess('Account created. Sign in to open your workspace.')
      } else onAuthenticated(await api.login(input))
    } catch (error) {
      const result = submissionError(error, ['email', 'password'])
      setErrors(result.errors)
      setMessage(
        error instanceof ApiError && error.status === 401
          ? 'The email or password is incorrect, or your account is temporarily locked.'
          : result.message,
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="auth-shell">
      <aside className="auth-story">
        <Brand />
        <div className="story-copy">
          <span className="story-kicker">
            <span /> A LITTLE CLARITY, EVERY DAY
          </span>
          <p className="auth-headline">
            Your day.
            <br /> A little clearer.
          </p>
          <p className="story-description">
            A thoughtful space for the things you need to do.
            <br className="desktop-break" /> Less keeping track. More moving forward.
          </p>
          <div className="story-preview" aria-hidden="true">
            <div className="preview-caption">
              A GOOD DAY STARTS HERE <span>03</span>
            </div>
            <div className="preview-row">
              <span className="preview-check">
                <Icon name="check" size={15} />
              </span>
              <span className="preview-done">Make a little progress</span>
              <span className="preview-line" />
            </div>
            <div className="preview-row">
              <span className="preview-circle" />
              <span>Focus on what matters</span>
              <span className="preview-dot" />
            </div>
            <div className="preview-row">
              <span className="preview-circle" />
              <span>Leave room for tomorrow</span>
            </div>
          </div>
        </div>
        <p className="story-footer">SMALL STEPS. CLEAR DIRECTION.</p>
      </aside>
      <section className="auth-content" aria-labelledby="auth-title">
        <div className="auth-card">
          <div className="auth-topline">
            <span className="eyebrow">A SPACE FOR YOUR WORK</span>
            <span className="tiny-mark">01 / START</span>
          </div>
          <h1 id="auth-title">{copy.title}</h1>
          <p className="auth-description">{copy.description}</p>
          {(success || notice) && (
            <div className="notice" role="status">
              {success || notice}
            </div>
          )}
          <form ref={form} onSubmit={submit} noValidate aria-label={copy.submitLabel}>
            {message && (
              <div role="alert" className="error-banner">
                {message}
              </div>
            )}
            <fieldset disabled={busy} className="form-fields">
              <div className="field">
                <label htmlFor="email">Email</label>
                <input
                  id="email"
                  name="email"
                  type="email"
                  autoComplete="email"
                  placeholder="you@example.com"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  maxLength={254}
                  aria-invalid={!!errors.email}
                  aria-describedby={errors.email ? 'email-error' : undefined}
                  required
                />
                <FieldError name="email" errors={errors} />
              </div>
              <div className="field">
                <label htmlFor="password">Password</label>
                <input
                  id="password"
                  name="password"
                  type="password"
                  autoComplete={copy.passwordAutoComplete}
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  maxLength={128}
                  aria-invalid={!!errors.password}
                  aria-describedby={
                    [copy.passwordHintId, errors.password ? 'password-error' : '']
                      .filter(Boolean)
                      .join(' ') || undefined
                  }
                  required
                />
                {registering && (
                  <p className="field-hint" id="password-hint">
                    At least 8 characters, with uppercase and lowercase letters, a number, and a
                    symbol.
                  </p>
                )}
                <FieldError name="password" errors={errors} />
              </div>
            </fieldset>
            <button className="button primary auth-submit" type="submit" disabled={busy}>
              {busy ? copy.busyLabel : copy.submitLabel}
              {!busy && <Icon name="arrow" size={18} />}
            </button>
          </form>
          <p className="auth-switch">
            {copy.switchPrompt}{' '}
            <button
              className="text-button"
              type="button"
              disabled={busy}
              onClick={() => switchMode(!registering)}
            >
              {copy.switchLabel}
            </button>
          </p>
          <div className="auth-footnote">
            <span className="secure-dot" />
            Your tasks. Your workspace.
          </div>
        </div>
        <p className="auth-bottom">A LITTLE ORGANIZATION GOES A LONG WAY.</p>
      </section>
    </main>
  )
}
