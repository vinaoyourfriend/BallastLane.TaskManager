import type { Credentials, FieldErrors, TaskWrite } from '../api/types'

export function validateTask(input: TaskWrite): FieldErrors {
  void input
  return {}
}
export function validateCredentials(input: Credentials, registering: boolean): FieldErrors {
  void input
  void registering
  return {}
}
