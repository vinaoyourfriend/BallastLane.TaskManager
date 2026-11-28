import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { ApiError } from '../api/client'
import { TaskForm } from './TaskForm'

it('labels invalid fields, focuses the first error, and submits only the four task fields', async () => {
  const user = userEvent.setup()
  const save = vi.fn().mockResolvedValue(undefined)
  render(<TaskForm onSave={save} onClose={vi.fn()} />)
  await user.click(screen.getByRole('button', { name: 'Create task' }))
  expect(save).not.toHaveBeenCalled()
  expect(screen.getByLabelText('Title')).toHaveAttribute('aria-invalid', 'true')
  expect(screen.getByLabelText('Title')).toHaveFocus()
  expect(screen.getByText('Choose a valid due date.')).toBeVisible()
  await user.type(screen.getByLabelText('Title'), '  Prepare demo  ')
  await user.type(screen.getByLabelText('Description'), '  Walk through the app  ')
  await user.type(screen.getByLabelText('Due date'), '2026-12-15')
  await user.click(screen.getByRole('button', { name: 'Create task' }))
  await waitFor(() =>
    expect(save).toHaveBeenCalledWith({
      title: 'Prepare demo',
      description: 'Walk through the app',
      status: 'ToDo',
      dueDate: '2026-12-15',
    }),
  )
})

it('keeps edits after a failed save and renders both field and form-level errors', async () => {
  const user = userEvent.setup()
  const save = vi.fn().mockRejectedValue(
    new ApiError(400, 'Check your input.', {
      title: ['Choose a clearer title.'],
      csrfToken: ['Please retry this request.'],
    }),
  )
  render(
    <TaskForm
      task={{
        id: '1',
        title: 'Demo',
        description: '',
        status: 'InProgress',
        dueDate: '2026-12-15',
      }}
      onSave={save}
      onClose={vi.fn()}
    />,
  )
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  expect(await screen.findByText('Choose a clearer title.')).toBeVisible()
  expect(screen.getByRole('alert')).toHaveTextContent('Please retry this request.')
  expect(screen.getByLabelText('Title')).toHaveValue('Demo')
  expect(screen.getByLabelText('Status')).toHaveValue('InProgress')
})
