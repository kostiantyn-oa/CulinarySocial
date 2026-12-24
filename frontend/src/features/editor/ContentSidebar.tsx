import OpenInNewOutlined from '@mui/icons-material/OpenInNewOutlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Divider from '@mui/material/Divider'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { ContentStatus } from '../../api/types'
import { STATUS_LABELS } from '../recipes/labels'
import { SaveStatus } from './SaveStatus'
import type { SaveState } from './useDraftSaver'

interface ContentSidebarProps {
  server: { slug: string; status: ContentStatus; publishProblems: string[] } | null
  /** /blog або /menus — адреса публічної сторінки без slug */
  publicPath: string
  /** «Опублікований пост» — пояснює, чому немає автозбереження */
  publishedName: string
  deleteLabel: string
  /** Коротко поруч зі статусом: «4 хв читання», «5 страв» */
  summary?: string
  state: SaveState
  dirty: boolean
  publishing: boolean
  onSave: () => void
  onPublish: () => void
  onDelete: () => void
}

/** Бічна панель редактора поста й конструктора сету: статус, збереження, публікація, видалення. */
export function ContentSidebar({ server, publicPath, publishedName, deleteLabel, summary, state, dirty, publishing, onSave, onPublish, onDelete }: ContentSidebarProps) {
  const status = server?.status ?? 'Draft'
  const busy = state.phase === 'saving' || publishing

  return (
    <Card sx={{ position: { md: 'sticky' }, top: { md: 88 } }}>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Chip label={STATUS_LABELS[status]} color={status === 'Published' ? 'primary' : 'default'} variant={status === 'Published' ? 'filled' : 'outlined'} />
            {summary && (
              <Typography variant="body2" color="textSecondary">
                {summary}
              </Typography>
            )}
          </Stack>

          <SaveStatus state={state} dirty={dirty} isDraft={status === 'Draft'} hasServer={server !== null} publishedName={publishedName} />

          <Stack spacing={1}>
            <Button variant={status === 'Draft' ? 'outlined' : 'contained'} onClick={onSave} disabled={busy}>
              {status === 'Draft' ? 'Зберегти чернетку' : 'Зберегти зміни'}
            </Button>
            {status === 'Draft' && (
              <Button variant="contained" onClick={onPublish} disabled={busy} startIcon={publishing ? <CircularProgress size={16} color="inherit" /> : undefined}>
                Опублікувати
              </Button>
            )}
            {server && (
              <Button href={`${publicPath}/${server.slug}`} target="_blank" rel="noopener" startIcon={<OpenInNewOutlined />}>
                {status === 'Published' ? 'Відкрити сторінку' : 'Попередній перегляд'}
              </Button>
            )}
          </Stack>

          {server && server.publishProblems.length > 0 && status === 'Draft' && (
            <Alert severity="info" icon={false}>
              <Typography variant="subtitle2">Щоб опублікувати:</Typography>
              {server.publishProblems.join(' ')}
            </Alert>
          )}

          {server && (
            <>
              <Divider />
              <Button color="error" onClick={onDelete} disabled={busy}>
                {deleteLabel}
              </Button>
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
