import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogContentText from '@mui/material/DialogContentText'
import DialogTitle from '@mui/material/DialogTitle'

interface Props {
  restoreUntil: string | null
  busy: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** «Відновити акаунт?» — вхід у видалений акаунт протягом 30 днів. */
export function RestoreAccountDialog({ restoreUntil, busy, onConfirm, onCancel }: Props) {
  const date = restoreUntil ? new Date(restoreUntil).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', year: 'numeric' }) : ''

  return (
    <Dialog open={restoreUntil !== null} onClose={busy ? undefined : onCancel}>
      <DialogTitle>Відновити акаунт?</DialogTitle>
      <DialogContent>
        <DialogContentText>
          Ви видалили цей акаунт. До {date} його можна відновити разом із рецептами, підписками й налаштуваннями.
          Після цієї дати дані буде остаточно знеособлено.
        </DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={onCancel} disabled={busy}>
          Ні
        </Button>
        <Button variant="contained" onClick={onConfirm} disabled={busy}>
          {busy ? 'Відновлення…' : 'Відновити й увійти'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
