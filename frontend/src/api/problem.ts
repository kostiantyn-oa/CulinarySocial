import { AxiosError } from 'axios'
import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'

/** ProblemDetails (RFC 9457) з бекенда; errors — помилки по полях (ключі в camelCase). */
export interface ProblemDetails {
  status?: number
  title?: string
  detail?: string
  errors?: Record<string, string[]>
  /** Машинний код окремих випадків (account_deactivated) */
  code?: string
  /** Для account_deactivated: до якої дати акаунт можна відновити */
  restoreUntil?: string
  /** Для лімітів Culinary Assistant: коли запити знову будуть доступні */
  availableAt?: string | null
}

export function getProblem(error: unknown): ProblemDetails | null {
  if (error instanceof AxiosError && error.response?.data && typeof error.response.data === 'object') {
    return { status: error.response.status, ...(error.response.data as ProblemDetails) }
  }
  return null
}

/** Текст помилки для користувача: detail → title → загальне повідомлення. */
export function getErrorMessage(error: unknown, fallback = 'Щось пішло не так. Спробуйте ще раз.'): string {
  if (error instanceof AxiosError && !error.response) {
    return 'Немає зв\'язку із сервером. Перевірте, чи запущено бекенд.'
  }
  const problem = getProblem(error)
  return problem?.detail || problem?.title || fallback
}

/**
 * Розкладає помилки валідації з бекенда по полях форми react-hook-form.
 * Повертає true, якщо хоча б одна помилка лягла на поле (тоді загальне повідомлення зайве).
 */
export function applyFieldErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
): boolean {
  const errors = getProblem(error)?.errors
  if (!errors) return false

  let applied = false
  for (const field of fields) {
    const message = errors[field]?.[0]
    if (message) {
      setError(field, { type: 'server', message })
      applied = true
    }
  }
  return applied
}
