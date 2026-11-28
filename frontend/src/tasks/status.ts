import type { TaskStatus } from '../api/types'

export const statusLabels: Record<TaskStatus, string> = {
  ToDo: 'To do',
  InProgress: 'In progress',
  Done: 'Done',
}
