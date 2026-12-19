import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Container from '@mui/material/Container'
import { authApi } from '../../../api/auth'
import { getErrorMessage } from '../../../api/problem'
import { useNotify } from '../../../components/notify/useNotify'
import { useAuth } from '../useAuth'

/** Нагадування під шапкою: сайтом користуватися можна, публікувати — лише після підтвердження email. */
export function EmailConfirmationBanner() {
  const { user } = useAuth()
  const notify = useNotify()
  const [dismissed, setDismissed] = useState(false)
  const [sending, setSending] = useState(false)

  if (!user || user.emailConfirmed || dismissed) return null

  const resend = async () => {
    setSending(true)
    try {
      await authApi.resendConfirmation()
      notify(`Лист надіслано на ${user.email}.`, { severity: 'success' })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error' })
    } finally {
      setSending(false)
    }
  }

  return (
    <Container maxWidth="xl" sx={{ pt: 2 }}>
      <Alert
        severity="warning"
        variant="outlined"
        onClose={() => setDismissed(true)}
        action={
          <Button color="inherit" size="small" onClick={resend} disabled={sending}>
            Надіслати ще раз
          </Button>
        }
      >
        Підтвердьте email ({user.email}), щоб публікувати рецепти. Посилання — у листі.
      </Alert>
    </Container>
  )
}
