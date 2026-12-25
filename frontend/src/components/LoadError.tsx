import Button from '@mui/material/Button'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { StatusPage } from './StatusPage'

interface LoadErrorProps {
  error: unknown
  /** «Рецепт не знайдено» */
  notFoundTitle: string
  notFoundText: string
  /** Для редакторів: чому не можна відкрити чуже */
  forbiddenText?: string
  back: { to: string; label: string }
  onRetry: () => void
}

/** Сторінку не вдалося завантажити: немає об'єкта, немає доступу або збій (тоді можна повторити). */
export function LoadError({ error, notFoundTitle, notFoundText, forbiddenText, back, onRetry }: LoadErrorProps) {
  const status = getProblem(error)?.status
  const backButton = (variant: 'contained' | 'outlined') => (
    <Button variant={variant} component={RouterLink} to={back.to}>
      {back.label}
    </Button>
  )

  if (status === 404) {
    return (
      <StatusPage code="404" title={notFoundTitle} text={notFoundText}>
        {backButton('contained')}
      </StatusPage>
    )
  }
  if (status === 403) {
    return (
      <StatusPage code="403" title="Доступ заборонено" text={forbiddenText ?? getErrorMessage(error)}>
        {backButton('contained')}
      </StatusPage>
    )
  }
  return (
    <StatusPage title="Не вдалося завантажити" text={getErrorMessage(error)}>
      <Button variant="contained" onClick={onRetry}>
        Спробувати ще раз
      </Button>
      {backButton('outlined')}
    </StatusPage>
  )
}
