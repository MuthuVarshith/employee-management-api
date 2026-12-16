import { createBrowserRouter, Navigate, RouterProvider } from 'react-router-dom'
import { Layout } from './components/Layout'
import { RequireAuth } from './auth/RequireAuth'
import { Dashboard } from './pages/Dashboard'
import { Departments } from './pages/Departments'
import { Employees } from './pages/Employees'
import { Login } from './pages/Login'

const router = createBrowserRouter([
  { path: '/login', Component: Login },
  {
    // Everything below needs a token; the guard renders an Outlet for the layout.
    Component: RequireAuth,
    children: [
      {
        Component: Layout,
        children: [
          { index: true, Component: Dashboard },
          { path: 'employees', Component: Employees },
          { path: 'departments', Component: Departments },
        ],
      },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
])

export function App() {
  return <RouterProvider router={router} />
}
