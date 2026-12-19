import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import { useForm } from 'react-hook-form'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { authApi } from '../api/auth'
import { applyFieldErrors, getErrorMessage, getProblem } from '../api/problem'
import { muiField } from '../components/form/muiField'
import { AuthCard } from '../features/auth/components/AuthCard'
import { PasswordField } from '../features/auth/components/PasswordField'
import { useAuth } from '../features/auth/useAuth'
import { validatePassword } from '../features/auth/validation'

interface ResetForm {
  newPassword: string
  confirmPassword: string
}

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams()
  const token = searchParams.get('token')
  const { status, logout } = useAuth()
  const [done, setDone] = useState(false)
  const [formError, setFormError] = useState<string | null>(
    token ? null : 'У посиланні немає токена. Запросіть новий лист.',
  )

  const {
    register,
    handleSubmit,
    setError,
    getValues,
    formState: { errors, isSubmitting },
  } = useForm<ResetForm>({ mode: 'onTouched', defaultValues: { newPassword: '', confirmPassword: '' } })

  const onSubmit = handleSubmit(async ({ newPassword }) => {
    if (!token) return
    setFormError(null)
    try {
      await authApi.resetPassword(token, newPassword)
      // Бекенд завершив усі сесії — прибираємо й локальну, щоб увійти з новим паролем
      if (status === 'authenticated') await logout()
      setDone(true)
    } catch (error) {
      const tokenError = getProblem(error)?.errors?.token?.[0]
      if (tokenError) setFormError(tokenError)
      else if (!applyFieldErrors(error, setError, ['newPassword'])) setFormError(getErrorMessage(error))
    }
  })

  return (
    <AuthCard
      title="Новий пароль"
      footer={
        !done && (
          <Link component={RouterLink} to="/forgot-password" variant="body2">
            Запросити новий лист
          </Link>
        )
      }
    >
      {done ? (
        <Stack spacing={2}>
          <Alert severity="success">Пароль змінено. З міркувань безпеки ми завершили всі сесії — увійдіть знову.</Alert>
          <Button variant="contained" component={RouterLink} to="/login">
            Увійти
          </Button>
        </Stack>
      ) : (
        <Stack component="form" spacing={2} onSubmit={onSubmit} noValidate>
          {formError && <Alert severity="error">{formError}</Alert>}
          <PasswordField
            label="Новий пароль"
            autoComplete="new-password"
            autoFocus
            fullWidth
            disabled={!token}
            {...muiField(register('newPassword', { validate: validatePassword }), errors.newPassword)}
            helperText={errors.newPassword?.message ?? 'Щонайменше 8 символів, літера й цифра.'}
          />
          <PasswordField
            label="Повторіть пароль"
            autoComplete="new-password"
            fullWidth
            disabled={!token}
            {...muiField(
              register('confirmPassword', {
                validate: (v) => v === getValues('newPassword') || 'Паролі не збігаються.',
              }),
              errors.confirmPassword,
            )}
          />
          <Button type="submit" variant="contained" size="large" disabled={!token || isSubmitting}>
            Зберегти пароль
          </Button>
        </Stack>
      )}
    </AuthCard>
  )
}
