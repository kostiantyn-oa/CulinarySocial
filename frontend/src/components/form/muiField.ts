import type { FieldError, UseFormRegisterReturn } from 'react-hook-form'

/**
 * Пропси для MUI TextField з register() react-hook-form: ref має йти в саме поле вводу (inputRef),
 * а не в обгортку — тоді працює фокус на першому полі з помилкою.
 */
export function muiField(registration: UseFormRegisterReturn, error?: FieldError) {
  const { ref, ...rest } = registration
  return {
    ...rest,
    inputRef: ref,
    error: Boolean(error),
    helperText: error?.message,
  }
}
