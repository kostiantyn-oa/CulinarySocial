import Alert from '@mui/material/Alert'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import { useQuery } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import { AiSettingsForm } from './AiSettingsForm'
import { AiStats } from './AiStats'

/** Culinary Assistant: налаштування і статистика. */
export function AdminAssistant() {
  const { data, isPending, isError, error } = useQuery({ queryKey: ['admin', 'ai-settings'], queryFn: adminApi.aiSettings, staleTime: 0 })
  return (
    <Stack spacing={4}>
      {isPending && <CircularProgress aria-label="Завантаження налаштувань" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && <AiSettingsForm initial={data} />}
      <AiStats />
    </Stack>
  )
}
