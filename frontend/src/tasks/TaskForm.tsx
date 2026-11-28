import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { statuses } from '../api/types'
import { statusLabels } from './status'
import type { FieldErrors, TaskItem, TaskWrite } from '../api/types'
import { FieldError } from '../components/FormFeedback'
import { submissionError, useErrorFocus } from '../forms'
import { Modal } from '../components/Modal'
import { validateTask } from './validation'

export type TaskFormProps = {
  task?: TaskItem
  onSave: (input: TaskWrite) => Promise<void>
  onClose: () => void
}

export function TaskForm({ task, onSave, onClose }: TaskFormProps) {
  const [input, setInput] = useState<TaskWrite>({
    title: task?.title ?? '',
    description: task?.description ?? '',
    status: task?.status ?? 'ToDo',
    dueDate: task?.dueDate ?? '',
  })
  const [errors, setErrors] = useState<FieldErrors>({})
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  const form = useRef<HTMLFormElement>(null)
  useErrorFocus(errors, form)
  async function submit(event: FormEvent) {
    event.preventDefault()
    const body = { ...input, title: input.title.trim(), description: input.description.trim() }
    const invalid = validateTask(body)
    setErrors(invalid)
    setMessage('')
    if (Object.keys(invalid).length) {
      setMessage('Please check the highlighted fields.')
      return
    }
    setBusy(true)
    try {
      await onSave(body)
    } catch (error) {
      const result = submissionError(error, ['title', 'description', 'status', 'dueDate'])
      setErrors(result.errors)
      setMessage(result.message)
    } finally {
      setBusy(false)
    }
  }
  return (
    <Modal
      title={task ? 'Edit task.' : 'Make a little progress.'}
      subtitle="Give your next step a name and a little direction."
      onClose={onClose}
      busy={busy}
    >
      <form ref={form} onSubmit={submit} noValidate aria-label={task ? 'Edit task' : 'New task'}>
        {message && (
          <div role="alert" className="error-banner">
            {message}
          </div>
        )}
        <fieldset disabled={busy} className="form-fields">
          <div className="field">
            <label htmlFor="title">Title</label>
            <input
              id="title"
              value={input.title}
              maxLength={200}
              placeholder="What needs to get done?"
              onChange={(event) => setInput({ ...input, title: event.target.value })}
              aria-invalid={!!errors.title}
              aria-describedby={errors.title ? 'title-error' : undefined}
              required
              data-initial-focus
            />
            <FieldError name="title" errors={errors} />
          </div>
          <div className="field">
            <div className="field-label-row">
              <label htmlFor="description">Description</label>
              <span className="optional" id="description-hint">
                Optional
              </span>
            </div>
            <textarea
              id="description"
              rows={4}
              maxLength={2000}
              value={input.description}
              placeholder="A few details to help you get started."
              onChange={(event) => setInput({ ...input, description: event.target.value })}
              aria-invalid={!!errors.description}
              aria-describedby={
                errors.description ? 'description-hint description-error' : 'description-hint'
              }
            />
            <FieldError name="description" errors={errors} />
          </div>
          <div className="form-row">
            <div className="field">
              <label htmlFor="status">Status</label>
              <select
                id="status"
                value={input.status}
                onChange={(event) =>
                  setInput({ ...input, status: event.target.value as TaskWrite['status'] })
                }
                aria-invalid={!!errors.status}
                aria-describedby={errors.status ? 'status-error' : undefined}
              >
                {statuses.map((status) => (
                  <option key={status} value={status}>
                    {statusLabels[status]}
                  </option>
                ))}
              </select>
              <FieldError name="status" errors={errors} />
            </div>
            <div className="field">
              <label htmlFor="dueDate">Due date</label>
              {/* Mirrors S7: the domain rejects the default 0001-01-01 date sentinel. */}
              <input
                id="dueDate"
                type="date"
                value={input.dueDate}
                min="0001-01-02"
                max="9999-12-31"
                onChange={(event) => setInput({ ...input, dueDate: event.target.value })}
                aria-invalid={!!errors.dueDate}
                aria-describedby={errors.dueDate ? 'dueDate-error' : undefined}
                required
              />
              <FieldError name="dueDate" errors={errors} />
            </div>
          </div>
        </fieldset>
        <div className="modal-actions">
          <button className="button secondary" type="button" disabled={busy} onClick={onClose}>
            Cancel
          </button>
          <button className="button primary" type="submit" disabled={busy}>
            {busy ? 'Saving...' : task ? 'Save changes' : 'Create task'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
