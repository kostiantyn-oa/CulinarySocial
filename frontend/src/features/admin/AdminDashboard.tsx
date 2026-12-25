import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { adminApi } from '../../api/admin'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage } from '../../api/problem'
import type { MetricDto } from '../../api/types'
import { DailyActivity } from '../../components/charts/DailyActivity'
import { formatFullDay } from '../../components/charts/chartFormat'
import { metricDifference } from '../../components/metricDifference'
import { MetricTiles } from '../../components/MetricTiles'

/** Головне про сайт за тиждень. */
export function AdminDashboard() {
  const { data, isPending, isError, error } = useQuery({ queryKey: ['admin', 'dashboard'], queryFn: adminApi.dashboard, staleTime: 0 })
  if (isPending) return <CircularProgress aria-label="Завантаження дашборда" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  const metric = (label: string, m: MetricDto) => ({ label, value: m.total, notes: [`Нових за тиждень: ${m.current}`, metricDifference(m.current, m.previous)] })
  const { assistant } = data

  return (
    <Stack spacing={3}>
      <Typography color="textSecondary">
        {formatFullDay(data.from)} – {formatFullDay(data.to)}
      </Typography>
      <MetricTiles
        metrics={[
          metric('Користувачі', data.users),
          metric('Опубліковані рецепти', data.recipes),
          metric('Відгуки', data.reviews),
          { label: 'Заходили на сайт', value: data.activeUsers, notes: ['Різних людей за тиждень', metricDifference(data.activeUsers, data.previousActiveUsers)] },
        ]}
      />
      <DailyActivity
        daily={data.daily}
        height={180}
        charts={[
          { title: 'Перегляди рецептів', series: [{ key: 'views', label: 'Перегляди' }] },
          { title: 'Відгуки й коментарі', series: [{ key: 'discussions', label: 'Відгуки й коментарі' }] },
          { title: 'Нові рецепти', series: [{ key: 'recipes', label: 'Рецепти' }] },
          { title: 'Нові користувачі', series: [{ key: 'users', label: 'Користувачі' }] },
        ]}
      />
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
        <ModerationCard />
        <Card sx={{ flex: 1 }}>
          <CardContent>
            <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
              <Typography variant="h6" component="h2">
                Culinary Assistant
              </Typography>
              <Typography>
                {!assistant.enabled ? 'Вимкнено' : assistant.isMock ? 'Увімкнено, тестовий режим' : 'Увімкнено, відповідає справжній ШІ'}
              </Typography>
              <Typography color="textSecondary">
                Запитів за тиждень: {assistant.weekRequests}. Звернень до OpenRouter сьогодні: {assistant.callsToday} з {assistant.globalDailyLimit}.
              </Typography>
              <Button component={RouterLink} to="/admin?tab=assistant" sx={{ ml: -2 }}>
                Налаштування і статистика
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Stack>
    </Stack>
  )
}

function ModerationCard() {
  const { data } = useQuery({ queryKey: ['moderation', 'counts'], queryFn: moderationApi.counts, staleTime: 0 })
  const rows = data
    ? [
        { label: 'Скарги', count: data.reports, tab: 'reports' },
        { label: 'Повторна перевірка', count: data.appeals, tab: 'appeals' },
        { label: 'Заявки на верифікацію', count: data.verifications, tab: 'verification' },
        { label: 'Нові інгредієнти', count: data.ingredients, tab: 'ingredients' },
      ].filter((row) => row.count > 0)
    : []

  return (
    <Card sx={{ flex: 1 }}>
      <CardContent>
        <Stack spacing={1} sx={{ alignItems: 'flex-start' }}>
          <Typography variant="h6" component="h2">
            Чекає на модератора
          </Typography>
          {data && rows.length === 0 && <Typography color="textSecondary">Усе розглянуто.</Typography>}
          {rows.map((row) => (
            <Button key={row.tab} component={RouterLink} to={`/moderation?tab=${row.tab}`} sx={{ ml: -2 }}>
              {row.label}: {row.count}
            </Button>
          ))}
        </Stack>
      </CardContent>
    </Card>
  )
}
