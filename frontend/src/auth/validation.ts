import type { Credentials, FieldErrors } from '../api/types'

export function validateCredentials(input: Credentials, registering: boolean): FieldErrors {
  const errors: FieldErrors = {}
  if (!input.email.trim()) errors.email = ['Email is required.']
  else if (!/^[^\s@]+@[^\s@]+$/.test(input.email.trim()) || input.email.trim().length > 254)
    errors.email = ['Enter a valid email address.']
  if (!input.password.trim()) errors.password = ['Password is required.']
  else if (input.password.length > 128)
    errors.password = ['Password must have at most 128 characters.']
  else if (registering && input.password.length < 8)
    errors.password = ['Use at least 8 characters.']
  return errors
}
