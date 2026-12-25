import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { reportsApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { ModerationTargetType } from '../../api/types'
import { formatDateTime } from '../../lib/date'
import { COMMENT_MAX } from './moderationLabels'

interface HiddenNoticeProps {
  type: Extract<ModerationTargetType, 'Recipe' | 'Post' | 'MenuSet'>
  id: string
  /** Модератору, який дивиться чужий запис, — лише короткий рядок */
  isOwner: boolean
}

/** Приховано модерацією: причина й «Надіслати на повторну перевірку» для автора. */
export function HiddenNotice({ type, id, isOwner }: HiddenNoticeProps) {
  const queryClient = useQueryClient()
  const queryKey = ['appeals', type, id]
  const { data } = useQuery({ queryKey, queryFn: () => reportsApi.hidden(type, id), enabled: isOwner, staleTime: 0, retry: false })
  const [message, setMessage] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  // Не <form>: у редакторі цей блок стоїть усередині форми рецепта, а форма у формі недопустима
  const submit = async () => {
    setBusy(true)
    setError(null)
    try {
      queryClient.setQueryData(queryKey, await reportsApi.appeal(type, id, message.trim() || null))
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Alert severity="warning" sx={{ displayPrint: 'none', '& .MuiAlert-message': { flexGrow: 1, minWidth: 0 } }}>
      <Typography sx={{ fontWeight: 600 }}>Приховано модерацією{data?.hiddenAt ? ` ${formatDateTime(data.hiddenAt)}` : ''}</Typography>
      {!isOwner && 'Бачать лише автор і модератори.'}
      {isOwner && !data && 'Бачите лише ви та модератори.'}
      {data && (
        <Stack spacing={1.5} sx={{ mt: 0.5 }}>
          {data.reason && <Typography sx={{ overflowWrap: 'anywhere' }}>Причина: {data.reason}</Typography>}
          {data.lastRejection && <Typography sx={{ overflowWrap: 'anywhere' }}>Відповідь після повторної перевірки: {data.lastRejection}</Typography>}
          {data.reportsPending && <Typography>Модератор ще розглядає скарги. Рішення надійде у сповіщення.</Typography>}
          {data.appealPending && <Typography>Запит на повторну перевірку надіслано. Рішення надійде у сповіщення.</Typography>}
          {data.canAppeal && (
            <Stack spacing={1} sx={{ maxWidth: 560 }}>
              <Typography>Виправте зауваження, збережіть зміни й надішліть запис на повторну перевірку.</Typography>
              <TextField
                size="small"
                label="Що змінено (необов'язково)"
                multiline
                value={message}
                onChange={(e) => setMessage(e.target.value)}
                error={Boolean(error)}
                helperText={error}
                slotProps={{ htmlInput: { maxLength: COMMENT_MAX } }}
              />
              <Button variant="contained" onClick={() => void submit()} disabled={busy} sx={{ alignSelf: 'flex-start' }}>
                Надіслати на повторну перевірку
              </Button>
            </Stack>
          )}
        </Stack>
      )}
    </Alert>
  )
}
