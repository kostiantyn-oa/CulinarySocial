import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import { useForm } from 'react-hook-form'
import { Link as RouterLink } from 'react-router-dom'
import { authApi } from '../api/auth'
import { getErrorMessage } from '../api/problem'
import { muiField } from '../components/form/muiField'
import { AuthCard } from '../features/auth/components/AuthCard'
import { validateEmail } from '../features/auth/validation'

export default function ForgotPasswordPage() {
  const [sentTo, setSentTo] = useState<string | null>(null)
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<{ email: string }>({ defaultValues: { email: '' } })

  const onSubmit = handleSubmit(async ({ email }) => {
    setFormError(null)
    try {
      await authApi.forgotPassword(email.trim())
      setSentTo(email.trim())
    } catch (error) {
      setFormError(getErrorMessage(error))
    }
  })

  return (
    <AuthCard
      title="Відновлення пароля"
      subtitle={sentTo ? undefined : 'Вкажіть email акаунта — ми надішлемо посилання для нового пароля.'}
      footer={
        <Link component={RouterLink} to="/login" variant="body2">
          Повернутися до входу
        </Link>
      }
    >
      {sentTo ? (
        // Однакове повідомлення незалежно від того, чи є такий акаунт (не розкриваємо, хто зареєстрований)
        <Alert severity="success">
          Якщо акаунт з email {sentTo} існує, ми надіслали лист із посиланням. Воно дійсне 1 годину.
        </Alert>
      ) : (
        <Stack component="form" spacing={2} onSubmit={onSubmit} noValidate>
          {formError && <Alert severity="error">{formError}</Alert>}
          <TextField
            label="Email"
            type="email"
            autoComplete="email"
            autoFocus
            fullWidth
            {...muiField(register('email', { validate: validateEmail }), errors.email)}
          />
          <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
            Надіслати посилання
          </Button>
        </Stack>
      )}
    </AuthCard>
  )
}
