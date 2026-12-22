import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Divider from '@mui/material/Divider'
import Typography from '@mui/material/Typography'
import { GoogleLogin } from '@react-oauth/google'
import { useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../../api/problem'
import { useNotify } from '../../../components/notify/useNotify'
import { useThemeSettings } from '../../../theme/useThemeSettings'
import { googleClientId } from '../googleConfig'
import { getRestoreUntil } from '../restoreAccount'
import { useAuth } from '../useAuth'
import { RestoreAccountDialog } from './RestoreAccountDialog'

interface GoogleSignInButtonProps {
  mode: 'signin' | 'signup'
  returnUrl: string
}

/** Кнопка Google (офіційна, від Google Identity Services) з роздільником «або». */
export function GoogleSignInButton({ mode, returnUrl }: GoogleSignInButtonProps) {
  const { googleSignIn } = useAuth()
  const { mode: themeMode } = useThemeSettings()
  const navigate = useNavigate()
  const notify = useNotify()
  const [error, setError] = useState<string | null>(null)
  const [restore, setRestore] = useState<{ credential: string; until: string } | null>(null)
  const [restoring, setRestoring] = useState(false)

  if (!googleClientId) {
    return import.meta.env.DEV ? (
      <Typography variant="caption" color="text.secondary" sx={{ textAlign: 'center' }}>
        Вхід через Google вимкнено: задайте VITE_GOOGLE_CLIENT_ID у frontend/.env.local і перезапустіть npm run dev.
      </Typography>
    ) : null
  }

  const handleCredential = async (credential: string | undefined) => {
    if (!credential) {
      setError('Google не повернув дані для входу. Спробуйте ще раз.')
      return
    }
    setError(null)
    await signIn(credential, false)
  }

  const signIn = async (credential: string, restoreAccount: boolean) => {
    try {
      const result = await googleSignIn(credential, restoreAccount)
      if (restoreAccount) notify('Акаунт відновлено. З поверненням!', { severity: 'success' })
      if (result.isNewUser) {
        notify(`Ваш @username: @${result.user.userName}. Змінити можна в налаштуваннях.`, {
          severity: 'success',
          autoHideDuration: 10000,
          action: { label: 'Налаштування', onClick: () => navigate('/settings') },
        })
      }
      navigate(returnUrl, { replace: true })
    } catch (e) {
      const until = getRestoreUntil(e)
      if (until && !restoreAccount) setRestore({ credential, until })
      else setError(getErrorMessage(e))
    }
  }

  return (
    <>
      <Divider sx={{ color: 'text.secondary', typography: 'body2' }}>або</Divider>
      {error && <Alert severity="error">{error}</Alert>}
      <Box sx={{ display: 'flex', justifyContent: 'center', minHeight: 44 }}>
        <GoogleLogin
          onSuccess={(response) => void handleCredential(response.credential)}
          onError={() => setError('Не вдалося увійти через Google.')}
          text={mode === 'signup' ? 'signup_with' : 'signin_with'}
          theme={themeMode === 'dark' ? 'filled_black' : 'outline'}
          shape="rectangular"
          size="large"
          width={320}
        />
      </Box>
      <RestoreAccountDialog
        restoreUntil={restore?.until ?? null}
        busy={restoring}
        onCancel={() => setRestore(null)}
        onConfirm={() => {
          if (!restore) return
          setRestoring(true)
          void signIn(restore.credential, true).finally(() => {
            setRestoring(false)
            setRestore(null)
          })
        }}
      />
    </>
  )
}
