import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import ButtonBase from '@mui/material/ButtonBase'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CircularProgress from '@mui/material/CircularProgress'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Link from '@mui/material/Link'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { ModerationVerificationDto, VerificationStatus } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { formatDate } from '../../lib/date'
import { plural } from '../../lib/plural'
import { PhotoViewer } from '../reviews/PhotoViewer'
import { UserAvatar, UserName } from '../users/UserLabel'

const PAGE_SIZE = 20
const STATUSES: { value: VerificationStatus; label: string }[] = [
  { value: 'Pending', label: 'На розгляді' },
  { value: 'Approved', label: 'Схвалені' },
  { value: 'Rejected', label: 'Відхилені' },
]

/** Черга заявок на верифікацію: старіші першими. */
export function VerificationQueue() {
  const [status, setStatus] = useState<VerificationStatus>('Pending')
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error } = useQuery({
    queryKey: ['moderation', 'verifications', status, page],
    queryFn: () => moderationApi.verifications(status, page),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0
  if (data && page > Math.max(1, pages)) setPage(Math.max(1, pages)) // розглянули останню на сторінці

  return (
    <Stack spacing={2}>
      <ToggleButtonGroup
        exclusive
        size="small"
        value={status}
        aria-label="Статус заявок"
        onChange={(_, value: VerificationStatus | null) => {
          if (!value) return
          setStatus(value)
          setPage(1)
        }}
      >
        {STATUSES.map((s) => (
          <ToggleButton key={s.value} value={s.value} sx={{ textTransform: 'none' }}>
            {s.label}
          </ToggleButton>
        ))}
      </ToggleButtonGroup>

      {isPending && <CircularProgress aria-label="Завантаження заявок" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.items.length === 0 && <Typography color="textSecondary">{status === 'Pending' ? 'Нових заявок немає.' : 'Таких заявок немає.'}</Typography>}
      {data?.items.map((item) => (
        <VerificationItem key={item.request.id} item={item} />
      ))}
      {pages > 1 && <Pagination count={pages} page={page} onChange={(_, p) => setPage(p)} />}
    </Stack>
  )
}

function VerificationItem({ item }: { item: ModerationVerificationDto }) {
  const { request: r, applicant } = item
  const [viewerIndex, setViewerIndex] = useState<number | null>(null)
  const [decision, setDecision] = useState<'approve' | 'reject' | null>(null)

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center' }}>
            <UserAvatar user={applicant} />
            <div>
              <UserName user={applicant} />
              <Typography variant="body2" color="textSecondary">
                {item.publishedRecipes} {plural(item.publishedRecipes, ['рецепт', 'рецепти', 'рецептів'])} · заявка від {formatDate(r.createdAt)}
              </Typography>
            </div>
          </Stack>

          <Typography sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{r.text}</Typography>

          {r.links.length > 0 && (
            <Stack component="ul" spacing={0.5} sx={{ m: 0, pl: 2.5 }}>
              {r.links.map((link) => (
                <li key={link}>
                  <Link href={link} target="_blank" rel="noopener noreferrer nofollow" sx={{ overflowWrap: 'anywhere' }}>
                    {link}
                  </Link>
                </li>
              ))}
            </Stack>
          )}
          {r.photos.length > 0 && (
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
              {r.photos.map((photo, index) => (
                <ButtonBase key={photo.id} onClick={() => setViewerIndex(index)} aria-label={`Відкрити фото ${index + 1}`} sx={{ borderRadius: 1, overflow: 'hidden' }}>
                  <Box component="img" src={photo.url} alt="" loading="lazy" sx={{ display: 'block', width: 112, height: 112, objectFit: 'cover' }} />
                </ButtonBase>
              ))}
            </Stack>
          )}

          {r.status !== 'Pending' && (
            <Alert severity={r.status === 'Approved' ? 'success' : 'warning'} icon={false}>
              {r.status === 'Approved' ? 'Схвалено' : 'Відхилено'}
              {r.reviewedAt && ` ${formatDate(r.reviewedAt)}`}
              {item.moderatorName && `, ${item.moderatorName}`}
              {r.moderatorComment && `. ${r.moderatorComment}`}
            </Alert>
          )}
          {r.status === 'Pending' &&
            (item.canReview ? (
              <Stack direction="row" spacing={1}>
                <Button variant="contained" onClick={() => setDecision('approve')} disabled={!applicant}>
                  Схвалити
                </Button>
                <Button color="error" onClick={() => setDecision('reject')}>
                  Відхилити
                </Button>
              </Stack>
            ) : (
              <Alert severity="info">Це ваша заявка — її має розглянути інший модератор.</Alert>
            ))}
        </Stack>
      </CardContent>
      <PhotoViewer photos={r.photos.map((photo) => ({ photo, caption: applicant?.displayName ?? '' }))} index={viewerIndex} onIndexChange={setViewerIndex} />
      {decision && <DecisionDialog id={r.id} name={applicant?.displayName ?? 'користувач'} decision={decision} onClose={() => setDecision(null)} />}
    </Card>
  )
}

interface DecisionDialogProps {
  id: string
  name: string
  decision: 'approve' | 'reject'
  onClose: () => void
}

function DecisionDialog({ id, name, decision, onClose }: DecisionDialogProps) {
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [comment, setComment] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const reject = decision === 'reject'

  const submit = async () => {
    if (reject && !comment.trim()) {
      setError('Поясніть причину відмови.')
      return
    }
    setBusy(true)
    try {
      await (reject ? moderationApi.rejectVerification(id, comment.trim()) : moderationApi.approveVerification(id, comment.trim() || null))
      notify(reject ? 'Заявку відхилено.' : `${name} — тепер верифікований кухар.`, { severity: 'success' })
      void queryClient.invalidateQueries({ queryKey: ['moderation'] })
      for (const key of ['chefs', 'users', 'verification']) void queryClient.invalidateQueries({ queryKey: [key] })
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <DialogTitle>{reject ? 'Відхилити заявку?' : 'Схвалити заявку?'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2}>
          <Typography>
            {reject ? 'Автор заявки побачить причину й зможе подати нову заявку через 30 днів.' : `${name} отримає бейдж, блог, сети меню й фірмові рецепти.`}
          </Typography>
          <TextField
            label={reject ? 'Причина відмови' : "Коментар (необов'язково)"}
            required={reject}
            multiline
            minRows={2}
            autoFocus
            value={comment}
            onChange={(e) => {
              setComment(e.target.value)
              setError(null)
            }}
            error={Boolean(error)}
            helperText={error}
            slotProps={{ htmlInput: { maxLength: 500 } }}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={busy}>
          Скасувати
        </Button>
        <Button variant="contained" color={reject ? 'error' : 'primary'} onClick={() => void submit()} disabled={busy}>
          {reject ? 'Відхилити' : 'Схвалити'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
