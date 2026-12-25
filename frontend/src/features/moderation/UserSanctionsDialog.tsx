import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Divider from '@mui/material/Divider'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { ModerationUserDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { formatDateTime } from '../../lib/date'
import { REASON_MAX, SANCTION_LABELS } from './moderationLabels'
import { SanctionFields } from './SanctionFields'
import { parseSanction, type SanctionDraft } from './sanctionDraft'

/** Стан користувача, історія санкцій, нова санкція або розблокування. */
export function UserSanctionsDialog({ userId, onClose }: { userId: string; onClose: () => void }) {
  const queryKey = ['moderation', 'users', userId]
  const queryClient = useQueryClient()
  const { data, isPending, isError, error } = useQuery({ queryKey, queryFn: () => moderationApi.user(userId), staleTime: 0 })

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Санкції{data ? `: ${data.user.displayName}` : ''}</DialogTitle>
      <DialogContent>
        {isPending && <CircularProgress aria-label="Завантаження санкцій" />}
        {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
        {data && (
          <Stack spacing={2}>
            {data.isBlocked && (
              <Alert severity="warning">
                Заблоковано {data.blockedUntil ? `до ${formatDateTime(data.blockedUntil)}` : 'безстроково'}. {data.blockReason}
              </Alert>
            )}
            {data.canSanction ? (
              <SanctionForm
                key={String(data.isBlocked)}
                user={data}
                onChanged={(next) => {
                  queryClient.setQueryData(queryKey, next)
                  void queryClient.invalidateQueries({ queryKey: ['moderation'], predicate: (q) => q.queryKey[1] !== 'users' })
                  void queryClient.invalidateQueries({ queryKey: ['admin'] })
                }}
              />
            ) : (
              <Alert severity="info">Санкції до модераторів застосовує лише адміністратор, а до себе — ніхто.</Alert>
            )}
            <Divider />
            <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600 }}>
              Історія
            </Typography>
            {data.sanctions.length === 0 && <Typography color="textSecondary">Порушень не було.</Typography>}
            {data.sanctions.map((s) => (
              <Box key={s.createdAt}>
                <Typography sx={{ fontWeight: 600 }}>
                  {SANCTION_LABELS[s.type]}
                  {s.until && ` до ${formatDateTime(s.until)}`}
                </Typography>
                <Typography sx={{ overflowWrap: 'anywhere' }}>{s.reason}</Typography>
                <Typography variant="body2" color="textSecondary">
                  {formatDateTime(s.createdAt)}
                  {s.moderatorName && ` · ${s.moderatorName}`}
                </Typography>
              </Box>
            ))}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрити</Button>
      </DialogActions>
    </Dialog>
  )
}

function SanctionForm({ user, onChanged }: { user: ModerationUserDto; onChanged: (user: ModerationUserDto) => void }) {
  const notify = useNotify()
  const [draft, setDraft] = useState<SanctionDraft>({ type: 'Warning', days: '7' })
  const [reason, setReason] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const run = async (action: () => Promise<ModerationUserDto>, message: string) => {
    setBusy(true)
    setError(null)
    try {
      onChanged(await action())
      setReason('')
      notify(message, { severity: 'success' })
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    event.stopPropagation()
    const sanction = parseSanction(draft)
    if (typeof sanction === 'string') return setError(sanction)
    if (!sanction) return
    if (!reason.trim()) return setError('Вкажіть причину: її побачить користувач.')
    void run(() => moderationApi.sanction(user.user.id, sanction, reason.trim()), 'Санкцію застосовано.')
  }

  return (
    <Stack component="form" spacing={2} onSubmit={submit} noValidate sx={{ pt: 1 }}>
      <SanctionFields
        value={draft}
        optional={false}
        onChange={(next) => {
          setDraft(next)
          setError(null)
        }}
      />
      <TextField
        label="Причина (побачить користувач)"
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
      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
        <Button type="submit" variant="contained" color="error" disabled={busy}>
          Застосувати
        </Button>
        {user.isBlocked && (
          <Button disabled={busy} onClick={() => void run(() => moderationApi.unblock(user.user.id, reason.trim() || null), 'Користувача розблоковано.')}>
            Розблокувати
          </Button>
        )}
      </Stack>
    </Stack>
  )
}
