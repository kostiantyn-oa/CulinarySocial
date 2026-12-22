import Alert from '@mui/material/Alert'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { assistantApi } from '../../api/assistant'
import { formatTime } from './assistantLabels'
import { QUOTA_KEY } from './useAssistantRequest'

/** Скільки запитів лишилося сьогодні, тестовий режим і попередження, якщо помічник недоступний. */
export function AssistantQuota({ enabled = true }: { enabled?: boolean }) {
  const quota = useQuery({ queryKey: QUOTA_KEY, queryFn: assistantApi.quota, enabled }).data
  return (
    <Stack spacing={1} sx={{ minHeight: 28, justifyContent: 'center' }}>
      {quota && (
        <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
          <Typography variant="body2" color="textSecondary" aria-live="polite">
            {quota.remaining > 0
              ? `Запитів на сьогодні: ${quota.remaining} із ${quota.limit}`
              : `Запити на сьогодні вичерпано, нові — о ${formatTime(quota.resetsAt)}`}
          </Typography>
          {quota.isMock && <Chip size="small" variant="outlined" label="Тестовий режим" />}
        </Stack>
      )}
      {quota && !quota.isAvailable && (
        <Alert severity="info">Помічник зараз недоступний. Перерахунок порцій, пошук за залишками й список покупок працюють далі.</Alert>
      )}
    </Stack>
  )
}
