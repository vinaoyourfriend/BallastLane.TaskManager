import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { ApiError } from '../api/client'
import type { ApiClient, TaskItem, TaskWrite } from '../api/types'
import { Workspace } from './Workspace'
import { TaskList } from './TaskList'

function client(items: TaskItem[] = []): ApiClient {
  return {
    session: vi.fn(),
    me: vi.fn(),
    login: vi.fn(),
    register: vi.fn(),
    logout: vi.fn().mockResolvedValue(undefined),
    listTasks: vi.fn().mockResolvedValue(items),
    createTask: vi
      .fn()
      .mockImplementation(async (input: TaskWrite) => ({ id: 'new-task', ...input })),
    updateTask: vi.fn().mockResolvedValue(undefined),
    deleteTask: vi.fn().mockResolvedValue(undefined),
  }
}
const account = { id: 'user', email: 'demo@example.test' }

it('creates, edits, and deletes only after confirmation, while keeping state and counts in sync', async () => {
  const api = client()
  const user = userEvent.setup()
  render(<Workspace api={api} user={account} onSignedOut={vi.fn()} />)
  await screen.findByText('A little space to get started.')
  await user.click(screen.getByRole('button', { name: 'New task' }))
  await user.type(screen.getByLabelText('Title'), 'Review frontend')
  await user.type(screen.getByLabelText('Due date'), '2026-12-15')
  await user.click(screen.getByRole('button', { name: 'Create task' }))
  const row = await screen.findByRole('article', { name: 'Review frontend' })
  expect(screen.getByText('1 of 1 tasks')).toBeVisible()
  await user.click(within(row).getByRole('button', { name: 'Edit task: Review frontend' }))
  await user.selectOptions(screen.getByLabelText('Status'), 'Done')
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  await waitFor(() =>
    expect(api.updateTask).toHaveBeenCalledWith('new-task', {
      title: 'Review frontend',
      description: '',
      status: 'Done',
      dueDate: '2026-12-15',
    }),
  )
  expect(within(screen.getByRole('article')).getByText('Done')).toBeVisible()
  await user.click(screen.getByRole('button', { name: 'Delete task: Review frontend' }))
  await user.click(screen.getByRole('button', { name: 'Keep task' }))
  expect(api.deleteTask).not.toHaveBeenCalled()
  expect(screen.getByRole('article')).toBeVisible()
  await user.click(screen.getByRole('button', { name: 'Delete task: Review frontend' }))
  await user.click(screen.getByRole('button', { name: 'Delete task' }))
  await waitFor(() => expect(api.deleteTask).toHaveBeenCalledWith('new-task'))
  expect(await screen.findByText('A little space to get started.')).toBeVisible()
})

it('supports list failure/retry and search with an explicit empty-filter state', async () => {
  const api = client([
    {
      id: '1',
      title: 'Review API',
      description: 'Authorization',
      status: 'ToDo',
      dueDate: '2020-01-01',
    },
  ])
  vi.mocked(api.listTasks).mockRejectedValueOnce(new ApiError(500, 'Please try again.'))
  const user = userEvent.setup()
  render(<Workspace api={api} user={account} onSignedOut={vi.fn()} />)
  expect(await screen.findByRole('alert')).toHaveTextContent('Please try again.')
  await user.click(screen.getByRole('button', { name: 'Try again' }))
  expect(await screen.findByRole('article', { name: 'Review API' })).toBeVisible()
  await user.type(screen.getByLabelText('Search tasks'), 'no-match')
  expect(screen.getByText('Nothing in this view.')).toBeVisible()
  await user.click(screen.getByRole('button', { name: 'Clear filters' }))
  expect(screen.getByRole('article', { name: 'Review API' })).toBeVisible()
})

it('removes an already-deleted task after a 404 and keeps the remaining tasks', async () => {
  const api = client([
    {
      id: 'missing',
      title: 'Deleted elsewhere',
      description: '',
      status: 'ToDo',
      dueDate: '2026-12-15',
    },
    {
      id: 'remaining',
      title: 'Still here',
      description: '',
      status: 'Done',
      dueDate: '2026-12-16',
    },
  ])
  vi.mocked(api.deleteTask).mockRejectedValue(new ApiError(404, 'This task could not be found.'))
  const user = userEvent.setup()
  render(<Workspace api={api} user={account} onSignedOut={vi.fn()} />)
  await user.click(await screen.findByRole('button', { name: 'Delete task: Deleted elsewhere' }))
  await user.click(screen.getByRole('button', { name: 'Delete task' }))
  await waitFor(() =>
    expect(screen.queryByRole('article', { name: 'Deleted elsewhere' })).not.toBeInTheDocument(),
  )
  expect(api.deleteTask).toHaveBeenCalledWith('missing')
  expect(screen.getByRole('article', { name: 'Still here' })).toBeVisible()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  expect(screen.getByText('1 of 1 tasks')).toBeVisible()
  expect(screen.getByRole('status')).toHaveTextContent('Task deleted.')
})

it('retains a task and offers a safe exit when deletion fails', async () => {
  const api = client([
    { id: '1', title: 'Keep this', description: '', status: 'ToDo', dueDate: '2026-12-15' },
  ])
  vi.mocked(api.deleteTask).mockRejectedValue(
    new ApiError(500, 'Unable to delete. Please try again.'),
  )
  const user = userEvent.setup()
  render(<Workspace api={api} user={account} onSignedOut={vi.fn()} />)
  await user.click(await screen.findByRole('button', { name: 'Delete task: Keep this' }))
  await user.click(screen.getByRole('button', { name: 'Delete task' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Unable to delete.')
  await user.click(screen.getByRole('button', { name: 'Keep task' }))
  expect(screen.getByRole('article', { name: 'Keep this' })).toBeVisible()
})

it('displays status and overdue dates without marking completed tasks overdue', () => {
  const items: TaskItem[] = [
    { id: '1', title: 'Open task', description: '', status: 'InProgress', dueDate: '2020-01-01' },
    { id: '2', title: 'Finished', description: '', status: 'Done', dueDate: '2020-01-01' },
  ]
  render(<TaskList tasks={items} onEdit={vi.fn()} onDelete={vi.fn()} />)
  expect(
    within(screen.getByRole('article', { name: 'Open task' })).getByText('Overdue'),
  ).toBeVisible()
  expect(
    within(screen.getByRole('article', { name: 'Finished' })).queryByText('Overdue'),
  ).not.toBeInTheDocument()
  expect(screen.getByText('In progress')).toBeVisible()
})
