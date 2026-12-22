import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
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
import { RestoreAccountDialog } from '../features/auth/components/RestoreAccountDialog'
import { getRestoreUntil } from '../features/auth/restoreAccount'
import { safeReturnUrl } from '../features/auth/safeReturnUrl'
import { useAuth } from '../features/auth/useAuth'

interface LoginForm {
  email: string
  password: string
}

export default function LoginPage() {
  const { status, login } = useAuth()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const returnUrl = safeReturnUrl(searchParams.get('returnUrl'))
  const [formError, setFormError] = useState<string | null>(null)
  const notify = useNotify()
  // Вхід у видалений акаунт: питаємо, чи відновити (дані форми чекають на відповідь)
  const [restore, setRestore] = useState<{ values: LoginForm; until: string } | null>(null)
  const [restoring, setRestoring] = useState(false)

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({ defaultValues: { email: '', password: '' } })

  if (status === 'authenticated') {
    return <Navigate to={returnUrl} replace />
  }

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      await login(values)
      navigate(returnUrl, { replace: true })
    } catch (error) {
      const until = getRestoreUntil(error)
      if (until) {
        setRestore({ values, until })
      } else if (!applyFieldErrors(error, setError, ['email', 'password'])) {
        setFormError(getErrorMessage(error))
      }
    }
  })

  const confirmRestore = async () => {
    if (!restore) return
    setRestoring(true)
    try {
      await login({ ...restore.values, restoreAccount: true })
      notify('Акаунт відновлено. З поверненням!', { severity: 'success' })
      navigate(returnUrl, { replace: true })
    } catch (error) {
      setFormError(getErrorMessage(error))
    } finally {
      setRestoring(false)
      setRestore(null)
    }
  }

  const registerLink = `/register${returnUrl !== '/' ? `?returnUrl=${encodeURIComponent(returnUrl)}` : ''}`

  return (
    <AuthCard
      title="Вхід"
      subtitle="Увійдіть, щоб зберігати рецепти, писати відгуки та користуватися Culinary Assistant."
      footer={
        <Typography variant="body2" color="text.secondary">
          Ще немає акаунта?{' '}
          <Link component={RouterLink} to={registerLink}>
            Зареєструватися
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
          {...muiField(register('email', { required: 'Вкажіть email.' }), errors.email)}
        />

        <PasswordField
          label="Пароль"
          autoComplete="current-password"
          fullWidth
          {...muiField(register('password', { required: 'Вкажіть пароль.' }), errors.password)}
        />

        <Link component={RouterLink} to="/forgot-password" variant="body2" sx={{ alignSelf: 'flex-end' }}>
          Забули пароль?
        </Link>

        <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
          {isSubmitting ? 'Вхід…' : 'Увійти'}
        </Button>

        <GoogleSignInButton mode="signin" returnUrl={returnUrl} />
      </Stack>

      <RestoreAccountDialog
        restoreUntil={restore?.until ?? null}
        busy={restoring}
        onConfirm={() => void confirmRestore()}
        onCancel={() => setRestore(null)}
      />
    </AuthCard>
  )
}
