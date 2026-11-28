import type { TaskItem } from '../api/types'

const dueDateFormatter = new Intl.DateTimeFormat('en-US', {
  month: 'short',
  day: 'numeric',
  year: 'numeric',
  timeZone: 'UTC',
})

export function localDate(date = new Date()): string {
  return [
    date.getFullYear(),
    String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0'),
  ].join('-')
}
export function isOverdue(task: TaskItem, now = new Date()): boolean {
  return task.status !== 'Done' && task.dueDate < localDate(now)
}
export function formatDueDate(value: string): string {
  return dueDateFormatter.format(new Date(value + 'T00:00:00Z'))
}
