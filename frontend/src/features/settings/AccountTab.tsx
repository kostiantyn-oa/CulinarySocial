import { useState, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogContentText from '@mui/material/DialogContentText'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { GoogleLogin } from '@react-oauth/google'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { meApi } from '../../api/me'
import { applyFieldErrors, getErrorMessage } from '../../api/problem'
import { muiField } from '../../components/form/muiField'
import { useNotify } from '../../components/notify/useNotify'
import { useThemeSettings } from '../../theme/useThemeSettings'
import { PasswordField } from '../auth/components/PasswordField'
import { googleClientId } from '../auth/googleConfig'
import { useAuth } from '../auth/useAuth'
import type { CurrentUser } from '../auth/types'

/** Акаунт і безпека: email, пароль, Google, видалення акаунта. */
export function AccountTab() {
  const { user } = useAuth()
  if (!user) return null
  return (
    <Stack spacing={3} sx={{ maxWidth: 720 }}>
      <EmailSection user={user} />
      <PasswordSection user={user} />
      <GoogleSection user={user} />
      <DeleteSection user={user} />
    </Stack>
  )
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>
          <Typography variant="h6" component="h2">
            {title}
          </Typography>
          {children}
        </Stack>
      </CardContent>
    </Card>
  )
}

function EmailSection({ user }: { user: CurrentUser }) {
  const { setUser } = useAuth()
  const notify = useNotify()
  const [error, setFormError] = useState<string | null>(null)
  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } =
    useForm<{ newEmail: string; currentPassword: string }>({ defaultValues: { newEmail: '', currentPassword: '' } })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      const updated = await meApi.changeEmail({ newEmail: values.newEmail, currentPassword: user.hasPassword ? values.currentPassword : null })
      setUser(updated)
      reset()
      notify(`Лист для підтвердження надіслано на ${updated.email}.`, { severity: 'success', autoHideDuration: 8000 })
    } catch (e) {
      if (!applyFieldErrors(e, setError, ['newEmail', 'currentPassword'])) setFormError(getErrorMessage(e))
    }
  })

  return (
    <Section title="Email">
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
        <Typography>{user.email}</Typography>
        <Chip size="small" color={user.emailConfirmed ? 'success' : 'warning'} variant="outlined" label={user.emailConfirmed ? 'підтверджено' : 'не підтверджено'} />
      </Stack>
      {error && <Alert severity="error">{error}</Alert>}
      <Stack component="form" spacing={2} onSubmit={onSubmit} noValidate>
        <TextField label="Новий email" type="email" autoComplete="email" {...muiField(register('newEmail', { required: 'Вкажіть email.' }), errors.newEmail)} />
        {user.hasPassword && (
          <PasswordField label="Поточний пароль" autoComplete="current-password" {...muiField(register('currentPassword'), errors.currentPassword)} />
        )}
        <Typography variant="body2" color="text.secondary">
          Новий email треба буде підтвердити — до того публікація рецептів недоступна.
        </Typography>
        <Box>
          <Button type="submit" variant="outlined" disabled={isSubmitting}>
            Змінити email
          </Button>
        </Box>
      </Stack>
    </Section>
  )
}

function PasswordSection({ user }: { user: CurrentUser }) {
  const { reloadUser } = useAuth()
  const notify = useNotify()
  const [error, setFormError] = useState<string | null>(null)
  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } =
    useForm<{ currentPassword: string; newPassword: string }>({ defaultValues: { currentPassword: '', newPassword: '' } })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      await meApi.changePassword({ currentPassword: user.hasPassword ? values.currentPassword : null, newPassword: values.newPassword })
      reset()
      await reloadUser() // hasPassword міг змінитися (Google-акаунт задав перший пароль)
      notify('Пароль змінено. Інші сесії завершено.', { severity: 'success' })
    } catch (e) {
      if (!applyFieldErrors(e, setError, ['currentPassword', 'newPassword'])) setFormError(getErrorMessage(e))
    }
  })

  return (
    <Section title={user.hasPassword ? 'Пароль' : 'Задати пароль'}>
      {!user.hasPassword && (
        <Typography variant="body2" color="text.secondary">
          Ви входите через Google. Пароль дозволить входити й за email, а також відв'язати Google.
        </Typography>
      )}
      {error && <Alert severity="error">{error}</Alert>}
      <Stack component="form" spacing={2} onSubmit={onSubmit} noValidate>
        {user.hasPassword && (
          <PasswordField label="Поточний пароль" autoComplete="current-password" {...muiField(register('currentPassword'), errors.currentPassword)} />
        )}
        <PasswordField
          label="Новий пароль"
          autoComplete="new-password"
          {...muiField(register('newPassword', { required: 'Вкажіть пароль.' }), errors.newPassword)}
          helperText={errors.newPassword?.message ?? 'Щонайменше 8 символів, літера й цифра.'}
        />
        <Box>
          <Button type="submit" variant="outlined" disabled={isSubmitting}>
            {user.hasPassword ? 'Змінити пароль' : 'Задати пароль'}
          </Button>
        </Box>
      </Stack>
    </Section>
  )
}

function GoogleSection({ user }: { user: CurrentUser }) {
  const { setUser } = useAuth()
  const { mode } = useThemeSettings()
  const notify = useNotify()
  const [error, setError] = useState<string | null>(null)

  const link = async (credential: string | undefined) => {
    if (!credential) return
    setError(null)
    try {
      setUser(await meApi.linkGoogle(credential))
      notify('Google-акаунт прив\'язано.', { severity: 'success' })
    } catch (e) {
      setError(getErrorMessage(e))
    }
  }

  const unlink = async () => {
    setError(null)
    try {
      setUser(await meApi.unlinkGoogle())
      notify('Google-акаунт відв\'язано.', { severity: 'success' })
    } catch (e) {
      setError(getErrorMessage(e))
    }
  }

  return (
    <Section title="Вхід через Google">
      {error && <Alert severity="error">{error}</Alert>}
      {user.isGoogleLinked ? (
        <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
          <Typography>Google-акаунт прив'язано — можна входити кнопкою Google.</Typography>
          <Button variant="outlined" color="error" onClick={() => void unlink()} disabled={!user.hasPassword}>
            Відв'язати Google
          </Button>
          {!user.hasPassword && (
            <Typography variant="body2" color="text.secondary">
              Щоб відв'язати Google, спершу задайте пароль — інакше не буде як увійти.
            </Typography>
          )}
        </Stack>
      ) : googleClientId ? (
        <Box>
          <GoogleLogin
            onSuccess={(response) => void link(response.credential)}
            onError={() => setError('Не вдалося зв\'язатися з Google.')}
            text="continue_with"
            theme={mode === 'dark' ? 'filled_black' : 'outline'}
            shape="rectangular"
          />
        </Box>
      ) : (
        <Typography variant="body2" color="text.secondary">
          Вхід через Google не налаштовано (VITE_GOOGLE_CLIENT_ID).
        </Typography>
      )}
    </Section>
  )
}

function DeleteSection({ user }: { user: CurrentUser }) {
  const { logout } = useAuth()
  const navigate = useNavigate()
  const notify = useNotify()
  const [open, setOpen] = useState(false)
  const [error, setFormError] = useState<string | null>(null)
  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } =
    useForm<{ confirmUserName: string; password: string }>({ defaultValues: { confirmUserName: '', password: '' } })

  const close = () => {
    setOpen(false)
    setFormError(null)
    reset()
  }

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      await meApi.deleteAccount({ confirmUserName: values.confirmUserName, password: user.hasPassword ? values.password : null })
      await logout()
      notify('Акаунт видалено. Протягом 30 днів його можна відновити — просто увійдіть.', { severity: 'info', autoHideDuration: 10000 })
      navigate('/', { replace: true })
    } catch (e) {
      if (!applyFieldErrors(e, setError, ['confirmUserName', 'password'])) setFormError(getErrorMessage(e))
    }
  })

  return (
    <Section title="Видалення акаунта">
      <Typography variant="body2" color="text.secondary">
        Профіль і рецепти одразу зникнуть із сайту. Протягом 30 днів акаунт можна відновити, просто увійшовши.
        Потім дані буде знеособлено, а ваші відгуки й коментарі лишаться з підписом «Видалений користувач».
      </Typography>
      <Box>
        <Button color="error" variant="outlined" onClick={() => setOpen(true)}>
          Видалити акаунт
        </Button>
      </Box>

      <Dialog open={open} onClose={isSubmitting ? undefined : close} fullWidth maxWidth="xs">
        <Box component="form" onSubmit={onSubmit} noValidate>
          <DialogTitle>Видалити акаунт?</DialogTitle>
          <DialogContent>
            <Stack spacing={2}>
              <DialogContentText>
                Щоб підтвердити, введіть свій username: <strong>{user.userName}</strong>
              </DialogContentText>
              {error && <Alert severity="error">{error}</Alert>}
              <TextField label="Username" autoComplete="off" {...muiField(register('confirmUserName'), errors.confirmUserName)} />
              {user.hasPassword && (
                <PasswordField label="Пароль" autoComplete="current-password" {...muiField(register('password'), errors.password)} />
              )}
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={close} disabled={isSubmitting}>
              Скасувати
            </Button>
            <Button type="submit" color="error" variant="contained" disabled={isSubmitting}>
              Видалити
            </Button>
          </DialogActions>
        </Box>
      </Dialog>
    </Section>
  )
}
