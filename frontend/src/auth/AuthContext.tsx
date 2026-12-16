import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { tokenStore, UNAUTHORIZED_EVENT } from '../api/client'
import { auth as authApi } from '../api/endpoints'
import type { UserRole } from '../api/types'

export interface Session {
  email: string
  displayName: string
  role: UserRole
}

interface AuthValue {
  session: Session | null
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => void
  /** Manager and Admin may create and edit employees; only Admin may delete or touch departments. */
  canEdit: boolean
  isAdmin: boolean
}

export const AuthContext = createContext<AuthValue | null>(null)

const SESSION_KEY = 'em.session'

/**
 * Reads the claims out of a JWT payload without verifying it. That is safe here because nothing
 * is trusted on the strength of it: the claims only decide which controls to render. The API
 * verifies the signature on every request and is the real authority.
 */
function readSession(token: string): Session | null {
  try {
    const payload = token.split('.')[1]
    if (!payload) return null

    const claims = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/'))) as Record<string, string>

    const role = claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? claims.role
    const email =
      claims['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ?? claims.email
    const displayName =
      claims['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ?? claims.name ?? email

    if (!role || !email) return null

    // exp is in seconds; a token already past it counts as absent rather than signed in.
    const exp = Number(claims.exp)
    if (Number.isFinite(exp) && exp * 1000 < Date.now()) return null

    return { email, displayName, role: role as UserRole }
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(() => {
    const token = tokenStore.get()
    if (!token) return null

    // The token is the source of truth for role and expiry; the stored copy only supplies the
    // display name, which is not a claim worth trusting on its own.
    const fromToken = readSession(token)
    if (!fromToken) return null

    const stored = sessionStorage.getItem(SESSION_KEY)
    if (!stored) return fromToken

    try {
      const saved = JSON.parse(stored) as Partial<Session>
      return { ...fromToken, displayName: saved.displayName ?? fromToken.displayName }
    } catch {
      return fromToken
    }
  })

  const signOut = useCallback(() => {
    tokenStore.clear()
    sessionStorage.removeItem(SESSION_KEY)
    setSession(null)
  }, [])

  // The client raises this when the API returns 401, so an expired token logs the user out of
  // the UI instead of leaving them on a page where every request silently fails.
  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, signOut)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, signOut)
  }, [signOut])

  const signIn = useCallback(async (email: string, password: string) => {
    const response = await authApi.login(email, password)
    tokenStore.set(response.accessToken)

    const next: Session = {
      email: response.email,
      displayName: response.displayName,
      role: response.role,
    }

    sessionStorage.setItem(SESSION_KEY, JSON.stringify(next))
    setSession(next)
  }, [])

  const value = useMemo<AuthValue>(
    () => ({
      session,
      signIn,
      signOut,
      canEdit: session?.role === 'Manager' || session?.role === 'Admin',
      isAdmin: session?.role === 'Admin',
    }),
    [session, signIn, signOut],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
