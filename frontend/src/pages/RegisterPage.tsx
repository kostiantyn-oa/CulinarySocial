import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import InputAdornment from '@mui/material/InputAdornment'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useForm } from 'react-hook-form'
import { Navigate, Link as RouterLink, useNavigate, useSearchParams } from 'react-router-dom'
import { applyFieldErrors, getErrorMessage } from '../api/problem'
import { muiField } from '../components/form/muiField'
import { useNotify } from '../components/notify/useNotify'
import { AuthCard } from '../features/auth/components/AuthCard'
import { GoogleSignInButton } from '../features/auth/components/GoogleSignInButton'
import { PasswordField } from '../features/auth/components/PasswordField'
import { safeReturnUrl } from '../features/auth/safeReturnUrl'
import { useAuth } from '../features/auth/useAuth'
import {
  DISPLAY_NAME_MAX,
  normalizeUserName,
  validateEmail,
  validatePassword,
  validateUserName,
} from '../features/auth/validation'

interface RegisterForm {
  email: string
  displayName: string
  userName: string
  password: string
}

const FIELDS = ['email', 'displayName', 'userName', 'password'] as const

export default function RegisterPage() {
  const { status, register: registerUser } = useAuth()
  const navigate = useNavigate()
  const notify = useNotify()
  const [searchParams] = useSearchParams()
  const returnUrl = safeReturnUrl(searchParams.get('returnUrl'))
  const [formError, setFormError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterForm>({
    mode: 'onTouched',
    defaultValues: { email: '', displayName: '', userName: '', password: '' },
  })

  if (status === 'authenticated') {
    return <Navigate to={returnUrl} replace />
  }

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      const result = await registerUser({
        ...values,
        email: values.email.trim(),
        userName: normalizeUserName(values.userName),
        displayName: values.displayName.trim(),
      })
      notify(`Ласкаво просимо! Ми надіслали лист для підтвердження на ${result.user.email}.`, { severity: 'success' })
      navigate(returnUrl, { replace: true })
    } catch (error) {
      if (!applyFieldErrors(error, setError, FIELDS)) {
        setFormError(getErrorMessage(error))
      }
    }
  })

  const loginLink = `/login${returnUrl !== '/' ? `?returnUrl=${encodeURIComponent(returnUrl)}` : ''}`

  return (
    <AuthCard
      title="Реєстрація"
      subtitle="Публікуйте авторські рецепти, зберігайте улюблені та адаптуйте їх під себе з Culinary Assistant."
      footer={
        <Typography variant="body2" color="text.secondary">
          Уже є акаунт?{' '}
          <Link component={RouterLink} to={loginLink}>
            Увійти
          </Link>
        </Typography>
      }
    >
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

        <TextField
          label="Ім'я"
          autoComplete="name"
          fullWidth
          {...muiField(
            register('displayName', {
              validate: (v) => (v.trim() ? true : "Вкажіть ім'я."),
              maxLength: { value: DISPLAY_NAME_MAX, message: `Не більше ${DISPLAY_NAME_MAX} символів.` },
            }),
            errors.displayName,
          )}
          helperText={errors.displayName?.message ?? 'Так вас бачитимуть інші користувачі.'}
        />

        <TextField
          label="Username"
          autoComplete="username"
          fullWidth
          slotProps={{ input: { startAdornment: <InputAdornment position="start">@</InputAdornment> } }}
          {...muiField(register('userName', { validate: validateUserName }), errors.userName)}
          helperText={errors.userName?.message ?? 'Адреса профілю: латиниця, цифри, «_» і «.».'}
        />

        <PasswordField
          label="Пароль"
          autoComplete="new-password"
          fullWidth
          {...muiField(register('password', { validate: validatePassword }), errors.password)}
          helperText={errors.password?.message ?? 'Щонайменше 8 символів, літера й цифра.'}
        />

        <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
          {isSubmitting ? 'Створення акаунта…' : 'Зареєструватися'}
        </Button>

        <GoogleSignInButton mode="signup" returnUrl={returnUrl} />
      </Stack>
    </AuthCard>
  )
}
