import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function Layout() {
  const { session, signOut } = useAuth()

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-name">Employee Management</div>
          <div className="brand-sub">ASP.NET Core 8 · React</div>
        </div>

        <nav className="nav">
          <NavLink to="/" end>
            Dashboard
          </NavLink>
          <NavLink to="/employees">Employees</NavLink>
          <NavLink to="/departments">Departments</NavLink>
        </nav>

        <div className="sidebar-foot">
          <div className="who">
            <div className="who-email">{session?.displayName}</div>
            <div>
              {session?.role} · {session?.email}
            </div>
          </div>
          <button type="button" className="btn btn-sm" onClick={signOut}>
            Sign out
          </button>
        </div>
      </aside>

      <div className="main">
        <Outlet />
      </div>
    </div>
  )
}

/** Page heading, so every screen gets the same title treatment. */
export function PageHeader({ title, description }: { title: string; description?: string }) {
  return (
    <header className="topbar">
      <h1>{title}</h1>
      {description && <p>{description}</p>}
    </header>
  )
}
