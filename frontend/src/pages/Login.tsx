import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { ErrorBox } from '../components/ui'

export function Login() {
  const { session, signIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [busy, setBusy] = useState(false)

  // Already signed in: skip the form rather than letting someone log in twice.
  if (session) return <Navigate to="/" replace />

  const destination = (location.state as { from?: string } | null)?.from ?? '/'

  async function onSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setBusy(true)

    try {
      await signIn(email, password)
      navigate(destination, { replace: true })
    } catch (e) {
      // The API deliberately returns the same message for an unknown email as for a wrong
      // password, so it is shown as-is rather than guessing which field was at fault.
      setError(e)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <div className="card login-card">
        <div className="login-head">
          <h1>Sign in</h1>
          <p>Employee Management</p>
        </div>

        <form className="login-body" onSubmit={onSubmit}>
          <ErrorBox error={error} />

          <div className="field">
            <label htmlFor="email">Email</label>
            <input
              id="email"
              type="email"
              autoComplete="username"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </div>

          <div className="field">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </div>

          <button type="submit" className="btn btn-primary" disabled={busy}>
            {busy ? 'Signing in…' : 'Sign in'}
          </button>

          <div className="login-tip">
            Accounts are created through <code>POST /api/auth/register</code>. The first one you
            register should be an Admin.
          </div>
        </form>
      </div>
    </div>
  )
}
