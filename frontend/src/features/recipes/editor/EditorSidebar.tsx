import CheckCircleOutlined from '@mui/icons-material/CheckCircleOutlined'
import ErrorOutlined from '@mui/icons-material/ErrorOutlined'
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
import type { RecipeEditorDto } from '../../../api/types'
import { useAllergenNames } from '../../dictionaries/useDictionaries'
import { dietLabels, STATUS_LABELS } from '../labels'
import type { SaveState } from './useRecipeSaver'

const time = (date: Date) => date.toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit' })

interface EditorSidebarProps {
  server: RecipeEditorDto | null
  state: SaveState
  dirty: boolean
  publishing: boolean
  onSave: () => void
  onPublish: () => void
  onDelete: () => void
}

export function EditorSidebar({ server, state, dirty, publishing, onSave, onPublish, onDelete }: EditorSidebarProps) {
  const allergenName = useAllergenNames()
  const status = server?.status ?? 'Draft'
  const saving = state.phase === 'saving'

  const diets = server ? dietLabels(server) : []

  return (
    <Card sx={{ position: { md: 'sticky' }, top: { md: 88 } }}>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Chip label={STATUS_LABELS[status]} color={status === 'Published' ? 'primary' : 'default'} variant={status === 'Published' ? 'filled' : 'outlined'} />
            {server && status !== 'Draft' && <Typography variant="body2" color="text.secondary">версія {server.version}</Typography>}
          </Stack>

          <SaveStatus state={state} dirty={dirty} isDraft={status === 'Draft'} hasServer={server !== null} />

          <Stack spacing={1}>
            <Button variant={status === 'Draft' ? 'outlined' : 'contained'} onClick={onSave} disabled={saving || publishing}>
              {status === 'Draft' ? 'Зберегти чернетку' : 'Зберегти зміни'}
            </Button>
            {status === 'Draft' && (
              <Button
                variant="contained"
                onClick={onPublish}
                disabled={saving || publishing || (server !== null && server.publishProblems.length > 0 && !dirty)}
                startIcon={publishing ? <CircularProgress size={16} color="inherit" /> : undefined}
              >
                Опублікувати
              </Button>
            )}
            {server && (
              <Button
                href={`/recipes/${server.slug}`}
                target="_blank"
                rel="noopener"
                startIcon={<OpenInNewOutlined />}
              >
                {status === 'Published' ? 'Відкрити сторінку' : 'Попередній перегляд'}
              </Button>
            )}
          </Stack>

          {server && server.publishProblems.length > 0 && status === 'Draft' && (
            <Alert severity="info" icon={false}>
              <Typography variant="subtitle2">Щоб опублікувати:</Typography>
              <ul style={{ margin: 0, paddingLeft: 18 }}>
                {server.publishProblems.map((p) => (
                  <li key={p}>{p}</li>
                ))}
              </ul>
            </Alert>
          )}

          {server && (diets.length > 0 || server.allergenSlugs.length > 0) && (
            <>
              <Divider />
              <div>
                <Typography variant="subtitle2" gutterBottom>
                  Мітки (автоматично)
                </Typography>
                <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                  {diets.map((d) => (
                    <Chip key={d} size="small" label={d} color="success" variant="outlined" />
                  ))}
                  {server.allergenSlugs.map((a) => (
                    <Chip key={a} size="small" label={allergenName(a)} color="warning" variant="outlined" />
                  ))}
                </Stack>
                <Typography variant="caption" color="text.secondary">
                  Оновлюються після збереження.
                </Typography>
              </div>
            </>
          )}

          {server && (
            <>
              <Divider />
              <Button color="error" onClick={onDelete} disabled={saving || publishing}>
                Видалити рецепт
              </Button>
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}

function SaveStatus({ state, dirty, isDraft, hasServer }: { state: SaveState; dirty: boolean; isDraft: boolean; hasServer: boolean }) {
  if (state.phase === 'saving') {
    return (
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
        <CircularProgress size={16} />
        <Typography variant="body2">Зберігається…</Typography>
      </Stack>
    )
  }
  if (state.phase === 'error') {
    return (
      <Alert severity="error" icon={<ErrorOutlined fontSize="inherit" />}>
        {state.message}
      </Alert>
    )
  }
  if (dirty) {
    return (
      <Typography variant="body2" color="text.secondary">
        {isDraft
          ? hasServer
            ? 'Є незбережені зміни — автозбереження кожні 30 с.'
            : 'Вкажіть назву — і чернетка збережеться автоматично.'
          : 'Є незбережені зміни. Опублікований рецепт зберігається лише вручну.'}
      </Typography>
    )
  }
  if (state.savedAt) {
    return (
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', color: 'success.main' }}>
        <CheckCircleOutlined fontSize="small" />
        <Typography variant="body2">Збережено о {time(state.savedAt)}</Typography>
      </Stack>
    )
  }
  return null
}
