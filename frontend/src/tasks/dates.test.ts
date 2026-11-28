import { expect, it } from 'vitest'
import { formatDueDate, isOverdue, localDate } from './dates'

it('compares dates against the local calendar day and excludes completed tasks', () => {
  const now = new Date(2026, 11, 15, 23, 30)
  const task = {
    id: '1',
    title: 'Demo',
    description: '',
    status: 'ToDo' as const,
    dueDate: '2026-12-14',
  }
  expect(localDate(now)).toBe('2026-12-15')
  expect(isOverdue(task, now)).toBe(true)
  expect(isOverdue({ ...task, dueDate: '2026-12-15' }, now)).toBe(false)
  expect(isOverdue({ ...task, status: 'Done' }, now)).toBe(false)
  expect(formatDueDate('2026-12-15')).toBe('Dec 15, 2026')
})
