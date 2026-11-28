import { statuses } from './types'
import type {
  ApiClient,
  Credentials,
  FieldErrors,
  Session,
  TaskItem,
  TaskWrite,
  User,
} from './types'

export class ApiError extends Error {
  status: number
  errors: FieldErrors
  constructor(status: number, message: string, errors: FieldErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.errors = errors
  }
}

function record(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function isUser(value: unknown): value is User {
  return record(value) && typeof value.id === 'string' && typeof value.email === 'string'
}
function isSession(value: unknown): value is Session {
  return (
    record(value) &&
    (value.authenticated === false || (value.authenticated === true && isUser(value.user)))
  )
}
function isTask(value: unknown): value is TaskItem {
  return (
    record(value) &&
    typeof value.id === 'string' &&
    typeof value.title === 'string' &&
    typeof value.description === 'string' &&
    statuses.some((status) => status === value.status) &&
    typeof value.dueDate === 'string' &&
    /^\d{4}-\d{2}-\d{2}$/.test(value.dueDate)
  )
}
function checked<T>(value: unknown, valid: (data: unknown) => data is T): T {
  if (!valid(value))
    throw new ApiError(502, 'The server returned an unexpected response. Please try again.')
  return value
}
function errorMessage(status: number) {
  if (status === 400) return 'Please check the highlighted fields.'
  if (status === 401) return 'Your session has expired. Sign in again.'
  if (status === 403) return 'You do not have permission to perform this action.'
  if (status === 404) return 'This task could not be found. Refresh your task list.'
  if (status === 409) return 'This email is already registered.'
  return 'The server could not complete your request. Please try again.'
}

export function createApiClient(
  options: { fetch?: typeof fetch; onUnauthorized?: () => void } = {},
): ApiClient {
  const transport =
    options.fetch ?? ((...args: Parameters<typeof fetch>) => globalThis.fetch(...args))
  async function request(
    route: string,
    init: RequestInit = {},
    protectedRequest = true,
  ): Promise<unknown> {
    let response: Response
    try {
      response = await transport(route, {
        ...init,
        credentials: 'same-origin',
        headers: { Accept: 'application/json', ...init.headers },
      })
    } catch (error) {
      if (
        typeof error === 'object' &&
        error !== null &&
        'name' in error &&
        error.name === 'AbortError'
      )
        throw error
      throw new ApiError(0, 'Unable to reach the server. Please try again.')
    }
    if (response.status === 401) {
      if (protectedRequest) options.onUnauthorized?.()
      throw new ApiError(401, errorMessage(401))
    }
    let text: string
    try {
      text = await response.text()
    } catch (error) {
      if (
        typeof error === 'object' &&
        error !== null &&
        'name' in error &&
        error.name === 'AbortError'
      )
        throw error
      throw new ApiError(0, 'Unable to reach the server. Please try again.')
    }
    let data: unknown
    try {
      data = text ? JSON.parse(text) : undefined
    } catch {
      data = undefined
    }
    if (!response.ok) {
      const errors: FieldErrors =
        record(data) && record(data.errors)
          ? Object.fromEntries(
              Object.entries(data.errors).filter(
                (entry): entry is [string, string[]] =>
                  Array.isArray(entry[1]) && entry[1].every((value) => typeof value === 'string'),
              ),
            )
          : {}
      throw new ApiError(response.status, errorMessage(response.status), errors)
    }
    return data
  }
  async function write(method: string, route: string, body?: unknown, protectedRequest = true) {
    // No token is cached: each write gets a token for the current identity, including after logout/login.
    const token = await request('/api/auth/csrf', {}, protectedRequest)
    if (!record(token) || typeof token.requestToken !== 'string')
      throw new ApiError(502, 'Unable to prepare your request. Please try again.')
    return request(
      route,
      {
        method,
        headers: {
          'X-CSRF-TOKEN': token.requestToken,
          ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
        },
        ...(body === undefined ? {} : { body: JSON.stringify(body) }),
      },
      protectedRequest,
    )
  }
  function taskBody(input: TaskWrite): TaskWrite {
    const { title, description, status, dueDate } = input
    return { title, description, status, dueDate }
  }
  const credentials = (input: Credentials) => ({
    email: input.email.trim(),
    password: input.password,
  })
  return {
    session: async (signal) => {
      const session = checked(await request('/api/auth/session', { signal }, false), isSession)
      return session.authenticated ? session.user : null
    },
    me: async (signal) => checked(await request('/api/auth/me', { signal }), isUser),
    login: async (input) =>
      checked(await write('POST', '/api/auth/login', credentials(input), false), isUser),
    register: async (input) =>
      checked(await write('POST', '/api/auth/register', credentials(input), false), isUser),
    logout: async () => {
      await write('POST', '/api/auth/logout')
    },
    listTasks: async (signal) =>
      checked(
        await request('/api/tasks', { signal }),
        (data): data is TaskItem[] => Array.isArray(data) && data.every(isTask),
      ),
    createTask: async (input) =>
      checked(await write('POST', '/api/tasks', taskBody(input)), isTask),
    updateTask: async (id, input) => {
      await write('PUT', '/api/tasks/' + encodeURIComponent(id), taskBody(input))
    },
    deleteTask: async (id) => {
      await write('DELETE', '/api/tasks/' + encodeURIComponent(id))
    },
  }
}
