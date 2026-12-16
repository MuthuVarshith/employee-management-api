import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './useAuth'
import type { UserRole } from '../api/types'

/**
 * Keeps unauthenticated users off a page, and optionally restricts it by role. This is a
 * convenience for the user, not a security boundary - the API authorises every request itself,
 * so hiding a route here only stops someone wandering into a page that would 403 anyway.
 */
export function RequireAuth({ roles }: { roles?: UserRole[] }) {
  const { session } = useAuth()
  const location = useLocation()

  if (!session) {
    // Remember where they were headed so sign-in can send them back there.
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (roles && !roles.includes(session.role)) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}
