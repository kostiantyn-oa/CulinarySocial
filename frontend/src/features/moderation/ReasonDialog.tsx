import { useState, type FormEvent } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { getErrorMessage } from '../../api/problem'
import { REASON_MAX } from './moderationLabels'

interface ReasonDialogProps {
  title: string
  text: string
  confirmLabel: string
  required: boolean
  color?: 'primary' | 'error'
  onConfirm: (reason: string) => Promise<void>
  onClose: () => void
}

/** Підтвердження дії модератора з причиною. */
export function ReasonDialog({ title, text, confirmLabel, required, color = 'primary', onConfirm, onClose }: ReasonDialogProps) {
  const [reason, setReason] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    event.stopPropagation()
    if (required && !reason.trim()) return setError('Вкажіть причину: її побачить автор.')
    setBusy(true)
    try {
      await onConfirm(reason.trim())
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>{title}</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography>{text}</Typography>
            <TextField
              label={required ? 'Причина' : "Причина (необов'язково)"}
              required={required}
              multiline
              minRows={2}
              autoFocus
              value={reason}
              onChange={(e) => {
                setReason(e.target.value)
                setError(null)
              }}
              error={Boolean(error)}
              helperText={error}
              slotProps={{ htmlInput: { maxLength: REASON_MAX } }}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" color={color} disabled={busy}>
            {confirmLabel}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
