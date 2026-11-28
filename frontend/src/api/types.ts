export const statuses = ['ToDo', 'InProgress', 'Done'] as const
export type TaskStatus = (typeof statuses)[number]
export type User = { id: string; email: string }
export type Session = { authenticated: false } | { authenticated: true; user: User }
export type Credentials = { email: string; password: string }
export type FieldErrors = Record<string, string[]>
export type TaskWrite = { title: string; description: string; status: TaskStatus; dueDate: string }
export type TaskItem = TaskWrite & { id: string }
export type ApiClient = {
  session: (signal?: AbortSignal) => Promise<User | null>
  login: (input: Credentials) => Promise<User>
  register: (input: Credentials) => Promise<User>
  logout: () => Promise<void>
  listTasks: (signal?: AbortSignal) => Promise<TaskItem[]>
  createTask: (input: TaskWrite) => Promise<TaskItem>
  updateTask: (id: string, input: TaskWrite) => Promise<void>
  deleteTask: (id: string) => Promise<void>
}
