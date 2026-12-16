import type { ReactNode } from 'react'
import { ApiError } from '../api/client'
import type { EmployeeStatus } from '../api/types'

/** Renders whatever the API said went wrong, including a 400's field errors and the trace id. */
export function ErrorBox({ error }: { error: unknown }) {
  if (!error) return null

  const apiError = error instanceof ApiError ? error : null
  const message = error instanceof Error ? error.message : 'Something went wrong.'
  const details = apiError?.validationMessages ?? []

  return (
    <div className="alert alert-error" role="alert">
      <div>{message}</div>
      {details.length > 1 && (
        <ul>
          {details.map((line) => (
            <li key={line}>{line}</li>
          ))}
        </ul>
      )}
      {/* Quoting this back is what makes a bug report findable in the API logs. */}
      {apiError?.problem?.traceId && (
        <div className="alert-trace">Trace: {apiError.problem.traceId}</div>
      )}
    </div>
  )
}

export function Loading({ rows = 4 }: { rows?: number }) {
  return (
    <div className="skeleton-rows" aria-busy="true" aria-label="Loading">
      {Array.from({ length: rows }, (_, i) => (
        <div key={i} className="skeleton" style={{ width: `${100 - i * 8}%` }} />
      ))}
    </div>
  )
}

export function Empty({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="empty">
      <div className="empty-title">{title}</div>
      {hint && <div>{hint}</div>}
    </div>
  )
}

export function Card({ title, actions, children }: { title?: string; actions?: ReactNode; children: ReactNode }) {
  return (
    <section className="card">
      {(title || actions) && (
        <header className="card-head">
          {title && <h2>{title}</h2>}
          {actions && <div className="row">{actions}</div>}
        </header>
      )}
      {children}
    </section>
  )
}

export function Stat({ label, value, note }: { label: string; value: ReactNode; note?: string }) {
  return (
    <div className="card stat">
      <div className="stat-label">{label}</div>
      <div className="stat-value">{value}</div>
      {note && <div className="stat-note">{note}</div>}
    </div>
  )
}

const employeeTone: Record<EmployeeStatus, string> = {
  Active: 'badge-ok',
  OnLeave: 'badge-warn',
  Terminated: 'badge-neutral',
}

export function StatusBadge({ status }: { status: EmployeeStatus }) {
  // "OnLeave" reads badly in a table; the other two are already plain words.
  const label = status === 'OnLeave' ? 'On leave' : status

  return <span className={`badge ${employeeTone[status] ?? 'badge-neutral'}`}>{label}</span>
}

export function Dialog({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  return (
    <div
      className="backdrop"
      role="dialog"
      aria-modal="true"
      aria-label={title}
      onClick={(e) => {
        // Only a click on the backdrop itself closes; one inside the card must not.
        if (e.target === e.currentTarget) onClose()
      }}
    >
      <div className="card dialog">
        <header className="card-head">
          <h2>{title}</h2>
          <button type="button" className="btn btn-sm" onClick={onClose}>
            Close
          </button>
        </header>
        <div className="card-body">{children}</div>
      </div>
    </div>
  )
}

/** Dates arrive as yyyy-MM-dd from DateOnly; rendered without a timezone shift. */
export function formatDate(value: string | null): string {
  if (!value) return '—'
  const [y, m, d] = value.slice(0, 10).split('-')
  if (!y || !m || !d) return value
  return `${d}/${m}/${y}`
}

export function formatDateTime(value: string | null): string {
  if (!value) return '—'
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime()) ? value : parsed.toLocaleString()
}

export function today(): string {
  return new Date().toISOString().slice(0, 10)
}
