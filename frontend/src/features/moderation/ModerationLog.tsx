import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import { moderationApi } from '../../api/moderation'
import type { ModerationActionType, ModerationLogDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { formatDateTime } from '../../lib/date'
import { ACTION_LABELS, itemLink, TARGET_LABELS } from './moderationLabels'
import { QueueList } from './QueueList'
import { ReasonDialog } from './ReasonDialog'
import { useModerated } from './useModerated'

/** Журнал: хто, що, коли й чому. Записи не змінюються й не видаляються. */
export function ModerationLog() {
  const [type, setType] = useState<ModerationActionType | ''>('')
  return (
    <Stack spacing={2}>
      <TextField select size="small" label="Дія" value={type} onChange={(e) => setType(e.target.value as ModerationActionType | '')} sx={{ maxWidth: 320 }} slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}>
        <MenuItem value="">Усі</MenuItem>
        {(Object.keys(ACTION_LABELS) as ModerationActionType[]).map((action) => (
          <MenuItem key={action} value={action}>
            {ACTION_LABELS[action]}
          </MenuItem>
        ))}
      </TextField>
      <QueueList
        key={type}
        queryKey={['log', type]}
        fetchPage={(page) => moderationApi.log(type || null, page)}
        empty="Записів немає."
        itemKey={(entry) => entry.id}
        renderItem={(entry) => <LogEntry entry={entry} />}
        spacing={0}
      />
    </Stack>
  )
}

function LogEntry({ entry }: { entry: ModerationLogDto }) {
  const notify = useNotify()
  const onDone = useModerated()
  const [restoring, setRestoring] = useState(false)
  const link = entry.item ? itemLink(entry.item) : null

  return (
    <Box sx={{ py: 1.5, borderBottom: 1, borderColor: 'divider' }}>
      <Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', alignItems: 'baseline', flexWrap: 'wrap', columnGap: 2 }}>
        <Typography sx={{ fontWeight: 600 }}>{ACTION_LABELS[entry.type]}</Typography>
        <Typography variant="body2" color="textSecondary">
          {formatDateTime(entry.createdAt)} · {entry.moderatorName ?? 'Система'}
        </Typography>
      </Stack>
      <Typography sx={{ overflowWrap: 'anywhere' }}>
        {TARGET_LABELS[entry.targetType]}:{' '}
        {link ? (
          <Link component={RouterLink} to={link}>
            {entry.label}
          </Link>
        ) : (
          entry.label
        )}
      </Typography>
      {entry.reason && (
        <Typography variant="body2" color="textSecondary" sx={{ overflowWrap: 'anywhere' }}>
          {entry.reason}
        </Typography>
      )}
      {entry.canRestore && (
        <Button size="small" onClick={() => setRestoring(true)} sx={{ ml: -0.5, mt: 0.5 }}>
          Повернути на сайт
        </Button>
      )}
      {restoring && (
        <ReasonDialog
          title="Повернути на сайт?"
          text={`${TARGET_LABELS[entry.targetType]} «${entry.label}» знову побачать усі.`}
          confirmLabel="Повернути"
          required={false}
          onClose={() => setRestoring(false)}
          onConfirm={async (reason) => {
            await moderationApi.restore(entry.targetType, entry.targetId, reason || null)
            notify('Повернуто на сайт.', { severity: 'success' })
            onDone()
          }}
        />
      )}
    </Box>
  )
}
