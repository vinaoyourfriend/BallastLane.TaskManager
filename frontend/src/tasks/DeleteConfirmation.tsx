import { useState } from 'react'
import type { TaskItem } from '../api/types'
import { submissionError } from '../forms'
import { Icon } from '../components/Icon'
import { Modal } from '../components/Modal'

export function DeleteConfirmation({
  task,
  onDelete,
  onClose,
}: {
  task: TaskItem
  onDelete: () => Promise<void>
  onClose: () => void
}) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  async function confirm() {
    setBusy(true)
    setError('')
    try {
      await onDelete()
    } catch (error) {
      setError(submissionError(error, []).message)
    } finally {
      setBusy(false)
    }
  }
  return (
    <Modal title="Delete this task?" busy={busy} onClose={onClose}>
      <div className="delete-symbol">
        <Icon name="trash" size={26} />
      </div>
      <p className="delete-description">
        You are about to delete <strong>{task.title}</strong>. This cannot be undone.
      </p>
      {error && (
        <div className="error-banner" role="alert">
          {error}
        </div>
      )}
      <div className="modal-actions">
        <button className="button secondary" data-initial-focus disabled={busy} onClick={onClose}>
          Keep task
        </button>
        <button className="button danger" disabled={busy} onClick={confirm}>
          {busy ? 'Deleting...' : 'Delete task'}
        </button>
      </div>
    </Modal>
  )
}
