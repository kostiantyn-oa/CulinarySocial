import { lazy, Suspense, useState } from 'react'
import Button from '@mui/material/Button'
import Grid from '@mui/material/Grid'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import type { ChartSeries } from './DailyChart'
import { formatFullDay } from './chartFormat'

// recharts важить більше за решту сторінки — вантажиться лише разом із графіками
const DailyChart = lazy(() => import('./DailyChart')) as unknown as typeof import('./DailyChart').default

interface DailyActivityProps<T extends { date: string }> {
  daily: T[]
  charts: { title: string; series: [ChartSeries<T>] | [ChartSeries<T>, ChartSeries<T>] }[]
  height?: number
}

/** Графіки за днями (по два в ряд) й ті самі дані таблицею — для екранних читачів і точних чисел. */
export function DailyActivity<T extends { date: string }>({ daily, charts, height = 240 }: DailyActivityProps<T>) {
  const [asTable, setAsTable] = useState(false)
  const columns = charts.flatMap((c) => c.series as ChartSeries<T>[])

  return (
    <Stack spacing={1}>
      <Grid container spacing={2}>
        {charts.map((chart) => (
          <Grid key={chart.title} size={{ xs: 12, lg: charts.length > 1 ? 6 : 12 }}>
            <Suspense fallback={<Skeleton variant="rounded" height={height + 80} />}>
              <DailyChart title={chart.title} data={daily} series={chart.series} height={height} />
            </Suspense>
          </Grid>
        ))}
      </Grid>
      <Button size="small" onClick={() => setAsTable((v) => !v)} aria-expanded={asTable} sx={{ alignSelf: 'flex-start' }}>
        {asTable ? 'Сховати таблицю' : 'Показати таблицею'}
      </Button>
      {asTable && (
        <TableContainer sx={{ maxHeight: 360, border: 1, borderColor: 'divider', borderRadius: 1 }}>
          <Table size="small" stickyHeader>
            <TableHead>
              <TableRow>
                <TableCell>День</TableCell>
                {columns.map((c) => (
                  <TableCell key={c.key} align="right">
                    {c.label}
                  </TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {[...daily].reverse().map((d) => (
                <TableRow key={d.date}>
                  <TableCell>{formatFullDay(d.date)}</TableCell>
                  {columns.map((c) => (
                    <TableCell key={c.key} align="right">
                      {String(d[c.key])}
                    </TableCell>
                  ))}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Stack>
  )
}
