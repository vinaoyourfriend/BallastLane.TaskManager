import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import App from './App'

function backend(loginFails = false) {
  let signedIn = false
  const json = (data: unknown, status = 200) => new Response(JSON.stringify(data), { status })
  const transport = vi.fn<typeof fetch>().mockImplementation(async (url, options) => {
    if (url === '/api/auth/csrf') return json({ requestToken: 'fresh-token' })
    if (url === '/api/auth/session') return json({ authenticated: false })
    if (url === '/api/auth/register') return json({ id: '1', email: 'new@example.test' }, 201)
    if (url === '/api/auth/login') {
      if (loginFails) return json({}, 401)
      signedIn = true
      return json({ id: '1', email: 'new@example.test' })
    }
    if (url === '/api/tasks') return json(signedIn ? [] : {}, signedIn ? 200 : 401)
    if (url === '/api/auth/logout' && options?.method === 'POST') {
      signedIn = false
      return new Response(null, { status: 204 })
    }
    return json({}, 404)
  })
  vi.stubGlobal('fetch', transport)
  return transport
}

it('registers without auto-login, then signs in and signs out', async () => {
  const transport = backend()
  const user = userEvent.setup()
  render(<App />)
  await screen.findByRole('heading', { name: 'Welcome back.' })
  expect(transport.mock.calls[0][0]).toBe('/api/auth/session')
  await user.click(screen.getByRole('button', { name: 'Create an account' }))
  await user.type(screen.getByLabelText('Email'), 'new@example.test')
  await user.type(screen.getByLabelText('Password'), 'Password123!')
  await user.click(screen.getByRole('button', { name: 'Create account' }))
  expect(await screen.findByText('Account created. Sign in to open your workspace.')).toBeVisible()
  expect(screen.queryByRole('heading', { name: 'Your tasks.' })).not.toBeInTheDocument()
  expect(screen.getByLabelText('Email')).toHaveValue('new@example.test')
  expect(screen.getByLabelText('Password')).toHaveValue('')
  await user.type(screen.getByLabelText('Password'), 'Password123!')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))
  expect(await screen.findByRole('heading', { name: 'Your tasks.' })).toBeVisible()
  expect(await screen.findByText('A little space to get started.')).toBeVisible()
  await user.click(screen.getByRole('button', { name: 'Sign out' }))
  expect(await screen.findByRole('heading', { name: 'Welcome back.' })).toBeVisible()
  expect(transport.mock.calls.filter(([url]) => url === '/api/auth/csrf')).toHaveLength(3)
})

it('shows invalid login feedback without rendering the workspace', async () => {
  backend(true)
  const user = userEvent.setup()
  render(<App />)
  await screen.findByRole('heading', { name: 'Welcome back.' })
  await user.type(screen.getByLabelText('Email'), 'new@example.test')
  await user.type(screen.getByLabelText('Password'), 'WrongPassword123!')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('email or password is incorrect')
  expect(screen.queryByRole('heading', { name: 'Your tasks.' })).not.toBeInTheDocument()
})

it('clears authenticated state when a protected request returns 401', async () => {
  const transport = backend()
  const user = userEvent.setup()
  render(<App />)
  await screen.findByRole('heading', { name: 'Welcome back.' })
  await user.type(screen.getByLabelText('Email'), 'new@example.test')
  await user.type(screen.getByLabelText('Password'), 'Password123!')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))
  await screen.findByRole('heading', { name: 'Your tasks.' })
  transport.mockImplementation(
    async (url) =>
      new Response(JSON.stringify(url === '/api/auth/csrf' ? { requestToken: 'token' } : {}), {
        status: url === '/api/auth/csrf' ? 200 : 401,
      }),
  )
  await user.click(screen.getByRole('button', { name: 'Refresh tasks' }))
  expect(await screen.findByRole('heading', { name: 'Welcome back.' })).toBeVisible()
  expect(screen.getByRole('status')).toHaveTextContent('session has expired')
})

it('offers retry when the initial session check cannot reach the server', async () => {
  const transport = vi.fn<typeof fetch>().mockRejectedValue(new TypeError('offline'))
  vi.stubGlobal('fetch', transport)
  const user = userEvent.setup()
  render(<App />)
  expect(await screen.findByRole('alert')).toHaveTextContent('reach the server')
  transport.mockResolvedValue(
    new Response(JSON.stringify({ authenticated: false }), { status: 200 }),
  )
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  await waitFor(() => expect(screen.getByRole('heading', { name: 'Welcome back.' })).toBeVisible())
})
