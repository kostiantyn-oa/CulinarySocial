import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import { authApi } from '../../api/auth'
import { getErrorMessage } from '../../api/problem'
import { useNotify } from '../../components/notify/useNotify'

/** Замість форми, коли дія потребує підтвердженого email: пояснення + повторний лист. */
export function ConfirmEmailNotice({ email, text }: { email: string; text: string }) {
  const notify = useNotify()
  const [sending, setSending] = useState(false)

  const resend = async () => {
    setSending(true)
    try {
      await authApi.resendConfirmation()
      notify(`Лист надіслано на ${email}.`, { severity: 'success' })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setSending(false)
    }
  }

  return (
    <Alert
      severity="info"
      action={
        <Button color="inherit" size="small" onClick={() => void resend()} disabled={sending}>
          Надіслати лист
        </Button>
      }
    >
      {text}
    </Alert>
  )
}
