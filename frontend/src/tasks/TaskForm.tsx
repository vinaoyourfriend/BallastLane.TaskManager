import type { TaskItem, TaskWrite } from '../api/types'

export type TaskFormProps = { task?: TaskItem; onSave: (input: TaskWrite) => Promise<void>; onClose: () => void }
export function TaskForm(props: TaskFormProps) { void props; return null }
