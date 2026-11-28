import { statuses } from '../api/types'
import type { FieldErrors, TaskWrite } from '../api/types'

export function validDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value.startsWith('0000-') || value === '0001-01-01')
    return false
  const date = new Date(value + 'T00:00:00Z')
  return !Number.isNaN(date.valueOf()) && date.toISOString().slice(0, 10) === value
}

export function validateTask(input: TaskWrite): FieldErrors {
  const errors: FieldErrors = {}
  if (!input.title.trim()) errors.title = ['Title is required.']
  else if (input.title.trim().length > 200)
    errors.title = ['Title must have at most 200 characters.']
  if (input.description.trim().length > 2000)
    errors.description = ['Description must have at most 2000 characters.']
  if (!validDate(input.dueDate)) errors.dueDate = ['Choose a valid due date.']
  if (!statuses.includes(input.status)) errors.status = ['Choose a status.']
  return errors
}
