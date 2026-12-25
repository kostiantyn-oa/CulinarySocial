import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Collapse from '@mui/material/Collapse'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { moderationApi } from '../../api/moderation'
import type { ReportGroupDto } from '../../api/types'
import { formatDateTime } from '../../lib/date'
import { plural } from '../../lib/plural'
import { DELETED_USER } from '../users/labels'
import { ModeratedItemView } from './ModeratedItemView'
import { REASON_LABELS } from './moderationLabels'
import { QueueList } from './QueueList'
import { ResolveDialog } from './ResolveDialog'
import { useModerated } from './useModerated'
import { UserSanctionsDialog } from './UserSanctionsDialog'

const AUTO_HIDE = 5

/** Скарги, згруповані за об'єктом: де їх більше — ті вгорі. */
export function ReportsQueue() {
  return (
    <QueueList
      queryKey={['reports']}
      fetchPage={moderationApi.reports}
      empty="Нових скарг немає."
      itemKey={(group) => group.item.id}
      renderItem={(group) => <ReportGroup group={group} />}
    />
  )
}

function ReportGroup({ group }: { group: ReportGroupDto }) {
  const { item, count } = group
  const onDone = useModerated()
  const [expanded, setExpanded] = useState(false)
  const [dialog, setDialog] = useState<'resolve' | 'user' | null>(null)
  const author = item.author

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography sx={{ fontWeight: 700 }}>
              {count} {plural(count, ['скарга', 'скарги', 'скарг'])}
            </Typography>
            {group.reasons.map((r) => (
              <Chip key={r.reason} size="small" variant="outlined" label={r.count > 1 ? `${REASON_LABELS[r.reason]} · ${r.count}` : REASON_LABELS[r.reason]} />
            ))}
            <Typography variant="body2" color="textSecondary">
              перша {formatDateTime(group.firstAt)}
            </Typography>
          </Stack>

          {item.isHidden && !item.isDeleted && <Alert severity="warning">Приховано автоматично: скарг щонайменше {AUTO_HIDE}. Підтвердіть або поверніть на сайт.</Alert>}

          <Box sx={{ pl: 2, borderLeft: 3, borderColor: 'divider' }}>
            <ModeratedItemView item={item} />
          </Box>

          {group.warnings > 0 && author && (
            <Typography variant="body2">
              {author.displayName}: уже {group.warnings} {plural(group.warnings, ['санкція', 'санкції', 'санкцій'])}
            </Typography>
          )}

          <Collapse in={expanded} unmountOnExit>
            <Stack spacing={1.5}>
              {group.reports.map((r) => (
                <div key={`${r.reporter?.id}-${r.createdAt}`}>
                  <Typography variant="body2" color="textSecondary">
                    {r.reporter?.displayName ?? DELETED_USER} · {REASON_LABELS[r.reason]} · {formatDateTime(r.createdAt)}
                  </Typography>
                  {r.comment && <Typography sx={{ overflowWrap: 'anywhere' }}>{r.comment}</Typography>}
                </div>
              ))}
            </Stack>
          </Collapse>

          {!group.canModerate && <Alert severity="info">Це ваш контент — скарги має розглянути інший модератор.</Alert>}
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {group.canModerate && (
              <Button variant="contained" onClick={() => setDialog('resolve')}>
                Розглянути
              </Button>
            )}
            <Button onClick={() => setExpanded((v) => !v)} aria-expanded={expanded}>
              {expanded ? 'Сховати скарги' : 'Хто й чому'}
            </Button>
            {author && group.canSanction && <Button onClick={() => setDialog('user')}>Історія автора</Button>}
          </Stack>
        </Stack>
      </CardContent>
      {dialog === 'resolve' && (
        <ResolveDialog
          type={item.type}
          id={item.id}
          hasReports
          canSanction={group.canSanction}
          isHidden={item.isHidden}
          isDeleted={item.isDeleted}
          onClose={() => setDialog(null)}
          onDone={onDone}
        />
      )}
      {dialog === 'user' && author && <UserSanctionsDialog userId={author.id} onClose={() => setDialog(null)} />}
    </Card>
  )
}
