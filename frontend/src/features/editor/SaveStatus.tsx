import CheckCircleOutlined from '@mui/icons-material/CheckCircleOutlined'
import ErrorOutlined from '@mui/icons-material/ErrorOutlined'
import Alert from '@mui/material/Alert'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { SaveState } from './useDraftSaver'

const time = (date: Date) => date.toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit' })

interface SaveStatusProps {
  state: SaveState
  dirty: boolean
  isDraft: boolean
  hasServer: boolean
  /** «Опублікований рецепт» — для підказки, чому немає автозбереження */
  publishedName: string
}

/** Рядок стану збереження в бічній панелі редактора. */
export function SaveStatus({ state, dirty, isDraft, hasServer, publishedName }: SaveStatusProps) {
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
      <Typography variant="body2" color="textSecondary">
        {isDraft
          ? hasServer
            ? 'Є незбережені зміни — автозбереження кожні 30 с.'
            : 'Щойно буде назва, чернетка збережеться автоматично.'
          : `Є незбережені зміни. ${publishedName} зберігається лише вручну.`}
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
