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
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { ModerationDecision, ModerationTargetType } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { REASON_MAX, TARGET_LABELS } from './moderationLabels'
import { SanctionFields } from './SanctionFields'
import { parseSanction, type SanctionDraft } from './sanctionDraft'

const DECISIONS: { value: ModerationDecision; label: string; hint: string; done: string }[] = [
  { value: 'Reject', label: 'Порушення немає', hint: 'Скарги закриються. Якщо запис приховано автоматично, він повернеться на сайт.', done: 'Скарги відхилено.' },
  { value: 'Hide', label: 'Приховати', hint: 'Бачитимуть лише автор і модератори. Повернути можна з журналу.', done: 'Приховано.' },
  { value: 'Delete', label: 'Видалити', hint: 'Повернути не можна.', done: 'Видалено.' },
  { value: 'SanctionOnly', label: 'Лише санкція для автора', hint: 'Сам запис лишиться на сайті.', done: 'Санкцію застосовано.' },
]

interface ResolveDialogProps {
  type: ModerationTargetType
  id: string
  /** Є скарги на розгляді: тоді їх можна відхилити */
  hasReports: boolean
  canSanction: boolean
  isHidden?: boolean
  isDeleted?: boolean
  onClose: () => void
  onDone: () => void
}

/** Рішення модератора: що зробити із записом і чи покарати автора. Причину побачить автор і збереже журнал. */
export function ResolveDialog({ type, id, hasReports, canSanction, isHidden = false, isDeleted = false, onClose, onDone }: ResolveDialogProps) {
  const notify = useNotify()
  const isContent = type !== 'User'
  const available = DECISIONS.filter(({ value }) => {
    if (value === 'Reject') return hasReports
    if (value === 'SanctionOnly') return canSanction
    return isContent && !isDeleted && (value !== 'Hide' || hasReports || !isHidden)
  })
  const [decision, setDecision] = useState<ModerationDecision | null>(available.length === 1 ? (available[0]?.value ?? null) : null)
  const [sanction, setSanction] = useState<SanctionDraft>({ type: 'None', days: '7' })
  const [reason, setReason] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  // «Лише санкція» без самої санкції не має змісту
  const draft: SanctionDraft = decision === 'SanctionOnly' && sanction.type === 'None' ? { ...sanction, type: 'Warning' } : sanction
  const showSanction = canSanction && decision !== null && decision !== 'Reject'

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    event.stopPropagation()
    if (!decision) return setError('Оберіть рішення.')
    if (decision !== 'Reject' && !reason.trim()) return setError('Вкажіть причину: її побачить автор.')
    const parsed = showSanction ? parseSanction(draft) : null
    if (typeof parsed === 'string') return setError(parsed)

    setBusy(true)
    try {
      await moderationApi.resolve(type, id, { decision, reason: reason.trim() || null, sanction: parsed })
      notify(DECISIONS.find((d) => d.value === decision)?.done ?? 'Готово.', { severity: 'success' })
      onDone()
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="sm" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>{TARGET_LABELS[type]}: рішення</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <RadioGroup
              aria-label="Рішення"
              value={decision}
              onChange={(_, value) => {
                setDecision(value as ModerationDecision)
                setError(null)
              }}
            >
              {available.map((d) => (
                <FormControlLabel
                  key={d.value}
                  value={d.value}
                  control={<Radio />}
                  sx={{ alignItems: 'flex-start', mb: 0.5 }}
                  label={
                    <Box sx={{ pt: 1 }}>
                      <Typography>{d.label}</Typography>
                      <Typography variant="body2" color="textSecondary">
                        {d.hint}
                      </Typography>
                    </Box>
                  }
                />
              ))}
            </RadioGroup>
            {showSanction && (
              <SanctionFields
                value={draft}
                optional={decision !== 'SanctionOnly'}
                onChange={(next) => {
                  setSanction(next)
                  setError(null)
                }}
              />
            )}
            <TextField
              label={decision === 'Reject' ? "Примітка для журналу (необов'язково)" : 'Причина (побачить автор)'}
              required={decision !== 'Reject'}
              multiline
              minRows={2}
              value={reason}
              onChange={(e) => {
                setReason(e.target.value)
                setError(null)
              }}
              slotProps={{ htmlInput: { maxLength: REASON_MAX } }}
            />
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" color={decision === 'Delete' ? 'error' : 'primary'} disabled={busy}>
            Підтвердити
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
