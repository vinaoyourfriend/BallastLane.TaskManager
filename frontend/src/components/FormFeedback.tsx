import type { FieldErrors } from '../api/types'

export function FieldError({ name, errors }: { name: string; errors: FieldErrors }) {
  return errors[name]?.length ? (
    <p className="field-error" id={name + '-error'}>
      {errors[name].join(' ')}
    </p>
  ) : null
}
