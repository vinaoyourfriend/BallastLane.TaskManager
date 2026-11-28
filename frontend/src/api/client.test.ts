import { describe, expect, it, vi } from 'vitest'
import { ApiError, createApiClient } from './client'

const user = { id: 'user-1', email: 'demo@example.test' }
const task = {
  id: 'task-1',
  title: 'Demo',
  description: '',
  status: 'ToDo' as const,
  dueDate: '2026-12-15',
}
const json = (data: unknown, status = 200) =>
  new Response(JSON.stringify(data), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })

describe('API client', () => {
  it('fetches a fresh token for each write, keeps cookies, and sends only allowed task fields', async () => {
    const transport = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(json({ requestToken: 'first-token' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(json({ requestToken: 'second-token' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const api = createApiClient({ fetch: transport })
    await api.updateTask(task.id, task)
    await api.deleteTask(task.id)
    expect(transport.mock.calls.map((call) => call[0])).toEqual([
      '/api/auth/csrf',
      '/api/tasks/task-1',
      '/api/auth/csrf',
      '/api/tasks/task-1',
    ])
    const update = transport.mock.calls[1][1]!
    expect(update.credentials).toBe('same-origin')
    expect(new Headers(update.headers).get('X-CSRF-TOKEN')).toBe('first-token')
    expect(JSON.parse(update.body as string)).toEqual({
      title: 'Demo',
      description: '',
      status: 'ToDo',
      dueDate: '2026-12-15',
    })
    expect(new Headers(transport.mock.calls[3][1]?.headers).get('X-CSRF-TOKEN')).toBe(
      'second-token',
    )
  })

  it('passes canonical field and form errors through without exposing server implementation text', async () => {
    const transport = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(json({ requestToken: 'token' }))
      .mockResolvedValueOnce(
        json(
          {
            title: 'Internal exception',
            errors: { title: ['Title is required.'], body: ['Check the request.'] },
          },
          400,
        ),
      )
    const api = createApiClient({ fetch: transport })
    await expect(api.createTask(task)).rejects.toMatchObject({
      status: 400,
      errors: { title: ['Title is required.'], body: ['Check the request.'] },
    })
  })

  it('clears the session on a protected 401, including a failed csrf request', async () => {
    const expired = vi.fn()
    const transport = vi.fn<typeof fetch>().mockImplementation(async () => json({}, 401))
    const api = createApiClient({ fetch: transport, onUnauthorized: expired })
    await expect(api.listTasks()).rejects.toMatchObject({ status: 401 })
    await expect(api.createTask(task)).rejects.toMatchObject({ status: 401 })
    expect(expired).toHaveBeenCalledTimes(2)
    expect(transport).toHaveBeenCalledTimes(2)
  })

  it('does not treat an expected anonymous session check or invalid login as session expiry', async () => {
    const expired = vi.fn()
    const transport = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(json({ authenticated: false }))
      .mockResolvedValueOnce(json({ requestToken: 'token' }))
      .mockResolvedValueOnce(json({}, 401))
    const api = createApiClient({ fetch: transport, onUnauthorized: expired })
    await expect(api.session()).resolves.toBeNull()
    await expect(api.login({ email: user.email, password: 'wrong' })).rejects.toMatchObject({
      status: 401,
    })
    expect(expired).not.toHaveBeenCalled()
  })

  it('handles non-JSON server errors and network failure with useful messages', async () => {
    const transport = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(new Response('proxy error', { status: 502 }))
      .mockRejectedValueOnce(new TypeError('network unavailable'))
    const api = createApiClient({ fetch: transport })
    await expect(api.session()).rejects.toMatchObject({
      status: 502,
      message: expect.stringContaining('try again'),
    })
    await expect(api.session()).rejects.toMatchObject({
      status: 0,
      message: expect.stringContaining('reach'),
    })
  })

  it('honors cancellation and rejects malformed successful responses', async () => {
    const abort = new DOMException('Aborted', 'AbortError')
    const transport = vi
      .fn<typeof fetch>()
      .mockRejectedValueOnce(abort)
      .mockResolvedValueOnce(json({}))
    const api = createApiClient({ fetch: transport })
    const controller = new AbortController()
    controller.abort()
    await expect(api.session(controller.signal)).rejects.toBe(abort)
    expect(transport.mock.calls[0][1]?.signal).toBe(controller.signal)
    await expect(api.listTasks()).rejects.toBeInstanceOf(ApiError)
  })

  it('validates successful user and task responses and supports bodyless logout', async () => {
    const transport = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(json({ requestToken: 'login' }))
      .mockResolvedValueOnce(json(user))
      .mockResolvedValueOnce(json([task]))
      .mockResolvedValueOnce(json({ requestToken: 'create' }))
      .mockResolvedValueOnce(json(task, 201))
      .mockResolvedValueOnce(json({ requestToken: 'logout' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const api = createApiClient({ fetch: transport })
    await expect(api.login({ email: user.email, password: 'Password123!' })).resolves.toEqual(user)
    await expect(api.listTasks()).resolves.toEqual([task])
    await expect(api.createTask(task)).resolves.toEqual(task)
    await expect(api.logout()).resolves.toBeUndefined()
  })
})

it('invalidates a protected session before trying to read a 401 response body', async () => {
  const response = json({}, 401)
  const read = vi.spyOn(response, 'text').mockRejectedValue(new TypeError('interrupted body'))
  const expired = vi.fn()
  const api = createApiClient({
    fetch: vi.fn<typeof fetch>().mockResolvedValue(response),
    onUnauthorized: expired,
  })
  await expect(api.listTasks()).rejects.toMatchObject({ status: 401 })
  expect(expired).toHaveBeenCalledOnce()
  expect(read).not.toHaveBeenCalled()
})

it('reports interrupted response bodies as a recoverable connection problem', async () => {
  const response = json({})
  vi.spyOn(response, 'text').mockRejectedValue(new TypeError('interrupted body'))
  const api = createApiClient({ fetch: vi.fn<typeof fetch>().mockResolvedValue(response) })
  await expect(api.session()).rejects.toMatchObject({
    status: 0,
    message: expect.stringContaining('reach'),
  })
})

it('uses the public session endpoint for anonymous and authenticated startup and validates its result', async () => {
  const transport = vi
    .fn<typeof fetch>()
    .mockResolvedValueOnce(json({ authenticated: false }))
    .mockResolvedValueOnce(json({ authenticated: true, user }))
    .mockResolvedValueOnce(json({ authenticated: true }))
  const api = createApiClient({ fetch: transport })
  await expect(api.session()).resolves.toBeNull()
  await expect(api.session()).resolves.toEqual(user)
  await expect(api.session()).rejects.toBeInstanceOf(ApiError)
  expect(transport.mock.calls.map(([url]) => url)).toEqual(Array(3).fill('/api/auth/session'))
  expect(transport.mock.calls[0][1]?.credentials).toBe('same-origin')
})
