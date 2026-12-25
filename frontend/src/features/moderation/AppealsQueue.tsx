import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { AppealDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { formatDateTime } from '../../lib/date'
import { ModeratedItemView } from './ModeratedItemView'
import { QueueList } from './QueueList'
import { ReasonDialog } from './ReasonDialog'
import { useModerated } from './useModerated'

/** Прохання авторів повернути приховане після виправлення. */
export function AppealsQueue() {
  return (
    <QueueList
      queryKey={['appeals']}
      fetchPage={moderationApi.appeals}
      empty="Запитів на повторну перевірку немає."
      itemKey={(appeal) => appeal.id}
      renderItem={(appeal) => <Appeal appeal={appeal} />}
    />
  )
}

function Appeal({ appeal }: { appeal: AppealDto }) {
  const notify = useNotify()
  const onDone = useModerated()
  const [rejecting, setRejecting] = useState(false)
  const [busy, setBusy] = useState(false)

  const approve = async () => {
    setBusy(true)
    try {
      await moderationApi.approveAppeal(appeal.id)
      notify('Повернуто на сайт.', { severity: 'success' })
      onDone()
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
      setBusy(false)
    }
  }

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>
          <Typography variant="body2" color="textSecondary">
            Запит від {formatDateTime(appeal.createdAt)}
          </Typography>
          <Box sx={{ pl: 2, borderLeft: 3, borderColor: 'divider' }}>
            <ModeratedItemView item={appeal.item} />
          </Box>
          {appeal.hiddenReason && <Typography sx={{ overflowWrap: 'anywhere' }}>Чому приховано: {appeal.hiddenReason}</Typography>}
          <Typography sx={{ overflowWrap: 'anywhere' }}>{appeal.message ? `Автор: ${appeal.message}` : 'Автор не залишив пояснення.'}</Typography>
          {appeal.canModerate ? (
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
              {!appeal.item.isDeleted && (
                <Button variant="contained" onClick={() => void approve()} disabled={busy}>
                  Повернути на сайт
                </Button>
              )}
              <Button color="error" onClick={() => setRejecting(true)} disabled={busy}>
                Лишити прихованим
              </Button>
            </Stack>
          ) : (
            <Alert severity="info">Це ваш запис — його має перевірити інший модератор.</Alert>
          )}
        </Stack>
      </CardContent>
      {rejecting && (
        <ReasonDialog
          title="Лишити прихованим?"
          text="Автор побачить пояснення, зможе виправити запис і надіслати його ще раз."
          confirmLabel="Лишити прихованим"
          color="error"
          required
          onClose={() => setRejecting(false)}
          onConfirm={async (reason) => {
            await moderationApi.rejectAppeal(appeal.id, reason)
            notify('Рішення надіслано автору.', { severity: 'success' })
            onDone()
          }}
        />
      )}
    </Card>
  )
}
