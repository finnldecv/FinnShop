import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ApiError } from '@/lib/api'

/** Shows ProblemDetails field errors under their fields; returns a form-level message otherwise. */
export function applyServerErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
): string | null {
  if (!(error instanceof ApiError))
    return 'Something went wrong. Please try again.'

  let matched = false
  for (const [key, messages] of Object.entries(error.fieldErrors)) {
    const field = fields.find((f) => f.toLowerCase() === key.toLowerCase())
    if (field && messages[0]) {
      setError(field, { message: messages[0] })
      matched = true
    }
  }
  return matched ? null : error.message
}
