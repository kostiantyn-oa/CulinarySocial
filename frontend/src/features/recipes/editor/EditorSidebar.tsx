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
import { SaveStatus } from '../../editor/SaveStatus'
import type { SaveState } from '../../editor/useDraftSaver'
import { dietLabels, STATUS_LABELS } from '../labels'
import { SignatureToggle } from './SignatureToggle'

interface EditorSidebarProps {
  server: RecipeEditorDto | null
  state: SaveState
  dirty: boolean
  publishing: boolean
  onSave: () => void
  onPublish: () => void
  onDelete: () => void
  /** «Фірмовий» змінюється окремим запитом, без збереження рецепта */
  onServerChange: (server: RecipeEditorDto) => void
}

export function EditorSidebar({ server, state, dirty, publishing, onSave, onPublish, onDelete, onServerChange }: EditorSidebarProps) {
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
            {server && status !== 'Draft' && <Typography variant="body2" color="textSecondary">версія {server.version}</Typography>}
          </Stack>

          <SaveStatus state={state} dirty={dirty} isDraft={status === 'Draft'} hasServer={server !== null} publishedName="Опублікований рецепт" />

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

          {server && status === 'Published' && <SignatureToggle server={server} onChange={onServerChange} />}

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
                <Typography variant="caption" color="textSecondary">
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
