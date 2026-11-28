import type { ApiClient, FieldErrors } from './types'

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

export function createApiClient(options: { fetch?: typeof fetch; onUnauthorized?: () => void } = {}): ApiClient {
  void options
  throw new Error('Not implemented')
}
