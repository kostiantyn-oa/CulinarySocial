import { useState } from 'react'
import Alert from '@mui/material/Alert'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import type { AiStatsDto, AiTypeStatsDto, StatsDays } from '../../api/types'
import { DailyActivity } from '../../components/charts/DailyActivity'
import { MetricTiles } from '../../components/MetricTiles'
import { PeriodToggle } from '../../components/PeriodToggle'
import { AI_TYPE_LABELS } from './adminLabels'

/** Запити до помічника й оцінки «корисно / некорисно». */
export function AiStats() {
  const [days, setDays] = useState<StatsDays>(7)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['admin', 'ai-stats', days],
    queryFn: () => adminApi.aiStats(days),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })

  return (
    <Stack component="section" spacing={3}>
      <Stack direction="row" useFlexGap sx={{ gap: 2, flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between' }}>
        <Typography variant="h6" component="h2">
          Статистика
        </Typography>
        <PeriodToggle value={days} onChange={setDays} />
      </Stack>
      {isPending && <CircularProgress aria-label="Завантаження статистики" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && (
        <Stack spacing={3} sx={{ opacity: isFetching ? 0.6 : 1 }}>
          <Tiles stats={data} />
          <DailyActivity
            daily={data.daily}
            charts={[
              {
                title: 'Запити за днями',
                series: [
                  { key: 'answers', label: 'Відповіді ШІ' },
                  { key: 'fromCache', label: 'З кешу' },
                ],
              },
              { title: 'Невдалі запити', series: [{ key: 'failed', label: 'Невдалі' }] },
            ]}
          />
          {data.byType.length === 0 ? <Typography color="textSecondary">За цей період помічником ще не користувалися.</Typography> : <TypesTable rows={data.byType} />}
        </Stack>
      )}
    </Stack>
  )
}

function Tiles({ stats }: { stats: AiStatsDto }) {
  const rated = stats.positive + stats.negative
  return (
    <MetricTiles
      metrics={[
        {
          label: 'Відповіді ШІ',
          value: stats.answers,
          notes: [`Людей: ${stats.users}`, ...(stats.mock > 0 ? [`З них тестових: ${stats.mock}`] : []), ...(stats.averageMs === null ? [] : [`У середньому ${seconds(stats.averageMs)} с`])],
        },
        { label: 'З кешу', value: stats.fromCache, notes: ['Квоти не витрачають'] },
        { label: 'Корисних відповідей', value: rated === 0 ? '—' : `${Math.round((stats.positive / rated) * 100)} %`, notes: [rated === 0 ? 'Оцінок ще немає' : `${stats.positive} з ${rated} оцінок`] },
        { label: 'Звернень до OpenRouter сьогодні', value: `${stats.callsToday} / ${stats.globalDailyLimit}`, notes: ['Повторні спроби теж рахуються'] },
      ]}
    />
  )
}

const seconds = (ms: number) => (ms / 1000).toLocaleString('uk-UA', { maximumFractionDigits: 1 })

function TypesTable({ rows }: { rows: AiTypeStatsDto[] }) {
  return (
    <TableContainer sx={{ border: 1, borderColor: 'divider', borderRadius: 1, '& .MuiTableCell-root': { px: { xs: 1, sm: 2 } } }}>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Можливість</TableCell>
            <TableCell align="right">Відповіді</TableCell>
            <TableCell align="right">З кешу</TableCell>
            <TableCell align="right">Невдалі</TableCell>
            <TableCell align="right">Корисно</TableCell>
            <TableCell align="right">Некорисно</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={row.type}>
              <TableCell>{AI_TYPE_LABELS[row.type]}</TableCell>
              <TableCell align="right">{row.answers}</TableCell>
              <TableCell align="right">{row.fromCache}</TableCell>
              <TableCell align="right">{row.failed}</TableCell>
              <TableCell align="right">{row.positive}</TableCell>
              <TableCell align="right">{row.negative}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
