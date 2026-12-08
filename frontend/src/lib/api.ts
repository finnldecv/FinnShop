import type { components } from '@/api/generated/schema'

export type AuthResponse = components['schemas']['AuthResponse']
type ProblemDetails = components['schemas']['ProblemDetails']
type ValidationProblemDetails =
  components['schemas']['ValidationProblemDetails']

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>
  /** The machine-readable `code` extension of the ProblemDetails, if any. */
  readonly code: string | undefined
  /** The whole ProblemDetails body, for extensions such as `products`. */
  readonly problem: Record<string, unknown>

  constructor(
    status: number,
    message: string,
    fieldErrors: Record<string, string[]> = {},
    problem: Record<string, unknown> = {},
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
    this.problem = problem
    this.code = typeof problem.code === 'string' ? problem.code : undefined
  }
}

// --- Session: the access token lives in memory only -------------------------

type SessionListener = (session: AuthResponse | null) => void

let accessToken: string | null = null
const listeners = new Set<SessionListener>()

export function getAccessToken() {
  return accessToken
}

export function setSession(session: AuthResponse | null) {
  accessToken = session?.accessToken ?? null
  listeners.forEach((listener) => listener(session))
}

export function subscribeSession(listener: SessionListener) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

// One refresh at a time: refresh tokens rotate, so two parallel calls would
// look like token reuse to the server.
let refreshing: Promise<AuthResponse | null> | null = null

export function refreshSession(): Promise<AuthResponse | null> {
  refreshing ??= (async () => {
    try {
      const response = await fetch('/api/auth/refresh', { method: 'POST' })
      if (!response.ok) {
        setSession(null)
        return null
      }
      const session = (await response.json()) as AuthResponse
      setSession(session)
      return session
    } catch {
      setSession(null)
      return null
    } finally {
      refreshing = null
    }
  })()
  return refreshing
}

// --- Requests ---------------------------------------------------------------

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  /** Skip the bearer token and the silent refresh (used by the auth endpoints). */
  anonymous?: boolean
  /** Extra request headers, for example `Idempotency-Key`. */
  headers?: Record<string, string>
}

async function send(path: string, options: RequestOptions) {
  const headers = new Headers(options.headers)
  // FormData sets its own multipart Content-Type (with the boundary).
  const isForm = options.body instanceof FormData
  if (options.body !== undefined && !isForm)
    headers.set('Content-Type', 'application/json')
  if (!options.anonymous && accessToken)
    headers.set('Authorization', `Bearer ${accessToken}`)

  return fetch(path, {
    method: options.method ?? 'GET',
    headers,
    body:
      options.body === undefined
        ? undefined
        : isForm
          ? (options.body as FormData)
          : JSON.stringify(options.body),
  })
}

async function toError(response: Response): Promise<ApiError> {
  let problem: (ProblemDetails & Partial<ValidationProblemDetails>) | null =
    null
  try {
    problem = (await response.json()) as ProblemDetails &
      Partial<ValidationProblemDetails>
  } catch {
    // Not JSON; fall back to the status line.
  }
  const message =
    problem?.title || problem?.detail || response.statusText || 'Request failed'
  return new ApiError(
    response.status,
    message,
    problem?.errors ?? {},
    (problem ?? {}) as Record<string, unknown>,
  )
}

export async function apiRequest<T = void>(
  path: string,
  options: RequestOptions = {},
): Promise<T> {
  let response = await send(path, options)

  if (response.status === 401 && !options.anonymous) {
    const session = await refreshSession()
    if (session) response = await send(path, options)
  }

  if (!response.ok) throw await toError(response)
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}
