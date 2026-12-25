import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import FormControlLabel from '@mui/material/FormControlLabel'
import Radio from '@mui/material/Radio'
import RadioGroup from '@mui/material/RadioGroup'
import TextField from '@mui/material/TextField'
import { reportsApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { ModerationTargetType, ReportReason } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { COMMENT_MAX, REASON_LABELS } from './moderationLabels'

const REASONS: ReportReason[] = ['Spam', 'Offensive', 'Plagiarism', 'WrongCategory', 'Other']

interface ReportDialogProps {
  type: ModerationTargetType
  id: string
  onClose: () => void
}

/** Скарга: причина зі списку й необов'язковий коментар (для «Інше» — обов'язковий). */
export function ReportDialog({ type, id, onClose }: ReportDialogProps) {
  const notify = useNotify()
  const [reason, setReason] = useState<ReportReason | null>(null)
  const [comment, setComment] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    event.stopPropagation() // діалог відкривають і всередині інших форм
    if (!reason) return setError('Оберіть причину.')
    if (reason === 'Other' && !comment.trim()) return setError('Поясніть, що не так.')
    setBusy(true)
    try {
      await reportsApi.create({ targetType: type, targetId: id, reason, comment: comment.trim() || null })
      notify('Дякуємо! Модератор перегляне скаргу.', { severity: 'success' })
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>Що не так?</DialogTitle>
        <DialogContent>
          <RadioGroup
            aria-label="Причина скарги"
            value={reason}
            onChange={(_, value) => {
              setReason(value as ReportReason)
              setError(null)
            }}
          >
            {REASONS.filter((r) => r !== 'WrongCategory' || type === 'Recipe').map((r) => (
              <FormControlLabel key={r} value={r} control={<Radio />} label={REASON_LABELS[r]} />
            ))}
          </RadioGroup>
          <TextField
            label={reason === 'Other' ? 'Поясніть, що не так' : "Коментар (необов'язково)"}
            required={reason === 'Other'}
            multiline
            minRows={2}
            fullWidth
            margin="normal"
            value={comment}
            onChange={(e) => {
              setComment(e.target.value)
              setError(null)
            }}
            helperText="Автор не дізнається, хто поскаржився."
            slotProps={{ htmlInput: { maxLength: COMMENT_MAX } }}
          />
          {error && <Alert severity="error">{error}</Alert>}
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Поскаржитися
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
