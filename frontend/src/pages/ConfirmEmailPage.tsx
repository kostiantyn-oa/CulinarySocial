import { useEffect, useRef, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { authApi } from '../api/auth'
import { getErrorMessage, getProblem } from '../api/problem'
import { useNotify } from '../components/notify/useNotify'
import { AuthCard } from '../features/auth/components/AuthCard'
import { useAuth } from '../features/auth/useAuth'

type State = { kind: 'loading' } | { kind: 'success' } | { kind: 'error'; message: string }

/** Сторінка з посилання в листі: сама надсилає POST /auth/confirm-email. */
export default function ConfirmEmailPage() {
  const [searchParams] = useSearchParams()
  const token = searchParams.get('token')
  const { status, reloadUser } = useAuth()
  const notify = useNotify()
  const [state, setState] = useState<State>(() =>
    token ? { kind: 'loading' } : { kind: 'error', message: 'У посиланні немає токена підтвердження.' },
  )
  const [resending, setResending] = useState(false)

  // Токен одноразовий: StrictMode викликає ефект двічі, а другий запит отримав би «посилання недійсне»
  const sent = useRef(false)

  useEffect(() => {
    if (!token || sent.current) return
    sent.current = true
    authApi
      .confirmEmail(token)
      .then(() => setState({ kind: 'success' }))
      .catch((error: unknown) => {
        const message = getProblem(error)?.errors?.token?.[0] ?? getErrorMessage(error)
        setState({ kind: 'error', message })
      })
  }, [token])

  // Якщо користувач увійшов — оновлюємо його дані, щоб зник банер «Підтвердьте email»
  useEffect(() => {
    if (state.kind === 'success' && status === 'authenticated') {
      void reloadUser()
    }
  }, [state.kind, status, reloadUser])

  const resend = async () => {
    setResending(true)
    try {
      await authApi.resendConfirmation()
      notify('Новий лист надіслано. Перевірте пошту.', { severity: 'success' })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error' })
    } finally {
      setResending(false)
    }
  }

  return (
    <AuthCard title="Підтвердження email">
      {state.kind === 'loading' && (
        <Stack sx={{ alignItems: 'center', py: 3 }}>
          <CircularProgress aria-label="Підтвердження" />
        </Stack>
      )}

      {state.kind === 'success' && (
        <Stack spacing={2}>
          <Alert severity="success">Email підтверджено. Тепер ви можете публікувати рецепти.</Alert>
          <Button variant="contained" component={RouterLink} to="/">
            На головну
          </Button>
        </Stack>
      )}

      {state.kind === 'error' && (
        <Stack spacing={2}>
          <Alert severity="error">{state.message}</Alert>
          {status === 'authenticated' ? (
            <Button variant="contained" onClick={resend} disabled={resending}>
              Надіслати лист повторно
            </Button>
          ) : (
            <Button variant="contained" component={RouterLink} to="/login?returnUrl=%2F">
              Увійти, щоб надіслати лист повторно
            </Button>
          )}
        </Stack>
      )}
    </AuthCard>
  )
}
