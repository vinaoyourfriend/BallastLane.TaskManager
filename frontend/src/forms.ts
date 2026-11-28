import { useEffect } from 'react'
import type { RefObject } from 'react'
import { ApiError } from './api/client'
import type { FieldErrors } from './api/types'

export function useErrorFocus(errors: FieldErrors, form: RefObject<HTMLFormElement | null>) {
  useEffect(() => {
    if (Object.keys(errors).length)
      form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }, [errors, form])
}
export function submissionError(error: unknown, fields: string[]) {
  if (error instanceof ApiError) {
    const general = Object.entries(error.errors)
      .filter(([key]) => !fields.includes(key))
      .flatMap(([, values]) => values)
    return { errors: error.errors, message: general.length ? general.join(' ') : error.message }
  }
  return { errors: {}, message: 'Something went wrong. Please try again.' }
}
