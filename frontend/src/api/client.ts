import type { ProblemDetails } from './types'

const TOKEN_KEY = 'em.token'

/**
 * sessionStorage, not localStorage: the token dies with the tab. Either is readable by injected
 * script, so neither is proof against XSS - this is the narrower blast radius of the two, and
 * the honest answer for a token-in-browser design. httpOnly cookies would be the real fix.
 */
export const tokenStore = {
  get: () => sessionStorage.getItem(TOKEN_KEY),
  set: (token: string) => sessionStorage.setItem(TOKEN_KEY, token),
  clear: () => sessionStorage.removeItem(TOKEN_KEY),
}

/** Carries the status and the parsed problem body so callers can react to 403 vs 409 vs 422. */
export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }

  /** The field errors from a 400, flattened into readable lines. */
  get validationMessages(): string[] {
    const errors = this.problem?.errors
    if (!errors) return []
    return Object.entries(errors).flatMap(([field, messages]) =>
      messages.map((m) => (field.startsWith('$') ? m : `${field}: ${m}`)),
    )
  }
}

/** Fired when the API rejects the token, so the app can clear it and show the login page. */
export const UNAUTHORIZED_EVENT = 'hr:unauthorized'

type Options = {
  method?: string
  body?: unknown
  /** Query values; null and undefined are dropped rather than sent as "null". */
  query?: Record<string, string | number | boolean | null | undefined>
}

export async function api<T>(path: string, options: Options = {}): Promise<T> {
  const { method = 'GET', body, query } = options

  const url = new URL(path, window.location.origin)
  if (query) {
    for (const [key, value] of Object.entries(query)) {
      if (value !== null && value !== undefined && value !== '') {
        url.searchParams.set(key, String(value))
      }
    }
  }

  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  const response = await fetch(url.toString().replace(window.location.origin, ''), {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (response.status === 401) {
    // The token is gone or expired. Clearing it here keeps every caller from having to.
    tokenStore.clear()
    window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
    throw new ApiError(401, null, 'Your session has expired. Please sign in again.')
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readProblem(response), await describe(response))
  }

  if (response.status === 204) return undefined as T

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  // The body can only be read once, so it is cloned for the second read in describe().
  try {
    return (await response.clone().json()) as ProblemDetails
  } catch {
    return null
  }
}

/** Prefers the API's own message; falls back to something a user can act on. */
async function describe(response: Response): Promise<string> {
  const problem = await readProblem(response)

  if (problem?.errors) {
    const first = Object.values(problem.errors)[0]?.[0]
    if (first) return first
  }

  if (problem?.detail) return problem.detail
  if (problem?.title) return problem.title

  switch (response.status) {
    case 403:
      return 'You do not have access to that.'
    case 404:
      return 'That record no longer exists.'
    case 409:
      return 'That conflicts with something already recorded.'
    default:
      return `Request failed (${response.status}).`
  }
}
