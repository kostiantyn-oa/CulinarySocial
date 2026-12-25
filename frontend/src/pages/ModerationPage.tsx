import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { moderationApi } from '../api/moderation'
import type { ModerationCountsDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { AppealsQueue } from '../features/moderation/AppealsQueue'
import { IngredientsQueue } from '../features/moderation/IngredientsQueue'
import { ModerationLog } from '../features/moderation/ModerationLog'
import { ReportsQueue } from '../features/moderation/ReportsQueue'
import { VerificationQueue } from '../features/moderation/VerificationQueue'

const TABS: { value: string; label: string; count?: keyof ModerationCountsDto }[] = [
  { value: 'reports', label: 'Скарги', count: 'reports' },
  { value: 'appeals', label: 'Повторна перевірка', count: 'appeals' },
  { value: 'verification', label: 'Верифікація', count: 'verifications' },
  { value: 'ingredients', label: 'Інгредієнти', count: 'ingredients' },
  { value: 'log', label: 'Журнал' },
]

/** /moderation?tab=… — черги модератора й журнал. Число біля вкладки — скільки чекає рішення. */
export default function ModerationPage() {
  const [params, setParams] = useSearchParams()
  const tab = TABS.find((t) => t.value === params.get('tab'))?.value ?? 'reports'
  const { data: counts } = useQuery({ queryKey: ['moderation', 'counts'], queryFn: moderationApi.counts, staleTime: 0, refetchInterval: 60_000 })
  useDocumentTitle('Панель модерації')

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Панель модерації
      </Typography>
      <Tabs
        value={tab}
        onChange={(_, value: string) => setParams(value === 'reports' ? {} : { tab: value }, { replace: true })}
        variant="scrollable"
        allowScrollButtonsMobile
        sx={{ borderBottom: 1, borderColor: 'divider' }}
      >
        {TABS.map(({ value, label, count }) => {
          const n = count && counts ? counts[count] : 0
          return <Tab key={value} value={value} label={n > 0 ? `${label} (${n})` : label} />
        })}
      </Tabs>
      {tab === 'reports' && <ReportsQueue />}
      {tab === 'appeals' && <AppealsQueue />}
      {tab === 'verification' && <VerificationQueue />}
      {tab === 'ingredients' && <IngredientsQueue />}
      {tab === 'log' && <ModerationLog />}
    </Stack>
  )
}
