import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useTheme } from '@mui/material/styles'
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { DailyActivityDto } from '../../../api/types'
import { countScale, formatDay, formatFullDay } from './statsFormat'

/** Кольори рядів, перевірені на розрізнюваність (зокрема для людей із дальтонізмом) окремо для кожного режиму. */
const SERIES = {
  light: { likes: '#257de0', saves: '#f47230' },
  dark: { likes: '#338ced', saves: '#e76624' },
} as const

interface Series {
  key: 'views' | 'likes' | 'saves'
  label: string
  color: string
}

/**
 * Два графіки замість одного з двома осями: переглядів у рази більше, ніж лайків,
 * і на спільній шкалі лайки злилися б із нулем.
 */
export default function StatsCharts({ daily }: { daily: DailyActivityDto[] }) {
  const theme = useTheme()
  const colors = SERIES[theme.palette.mode]
  const views: Series[] = [{ key: 'views', label: 'Перегляди', color: theme.palette.primary.main }]
  const reactions: Series[] = [
    { key: 'likes', label: 'Лайки', color: colors.likes },
    { key: 'saves', label: 'Збереження', color: colors.saves },
  ]

  const axis = { tick: { fill: theme.palette.text.secondary, fontSize: 12 }, tickLine: false, axisLine: { stroke: theme.palette.divider } }
  const common = (series: Series[]) => [
    <CartesianGrid key="grid" vertical={false} stroke={theme.palette.divider} />,
    <XAxis key="x" dataKey="date" tickFormatter={formatDay} minTickGap={24} {...axis} />,
    <YAxis key="y" width={40} {...countScale(Math.max(...daily.flatMap((d) => series.map((s) => d[s.key]))))} {...axis} axisLine={false} />,
    <Tooltip
      key="tip"
      isAnimationActive={false}
      cursor={series.length === 1 ? { fill: theme.palette.action.hover } : { stroke: theme.palette.text.secondary, strokeWidth: 1 }}
      content={({ active, payload }) => {
        const day = payload[0]?.payload as DailyActivityDto | undefined
        return active && day ? <DayTooltip day={day} series={series} /> : null
      }}
    />,
  ]

  return (
    <Stack direction={{ xs: 'column', lg: 'row' }} spacing={2}>
      <ChartCard title="Перегляди за днями" series={views}>
        <BarChart data={daily} margin={{ top: 8, right: 8, bottom: 0, left: 0 }}>
          {common(views)}
          <Bar dataKey="views" fill={theme.palette.primary.main} radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false} />
        </BarChart>
      </ChartCard>
      <ChartCard title="Лайки й збереження за днями" series={reactions}>
        <LineChart data={daily} margin={{ top: 8, right: 8, bottom: 0, left: 0 }}>
          {common(reactions)}
          {reactions.map((s) => (
            <Line
              key={s.key}
              dataKey={s.key}
              stroke={s.color}
              strokeWidth={2}
              strokeLinecap="round"
              strokeLinejoin="round"
              dot={false}
              activeDot={{ r: 5, stroke: theme.palette.background.paper, strokeWidth: 2 }}
              isAnimationActive={false}
            />
          ))}
        </LineChart>
      </ChartCard>
    </Stack>
  )
}

function ChartCard({ title, series, children }: { title: string; series: Series[]; children: ReactNode }) {
  return (
    <Card sx={{ flex: { lg: '1 1 0' }, minWidth: 0 }}>
      <CardContent>
        <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 1, mb: 2 }}>
          <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600 }}>
            {title}
          </Typography>
          {/* легенда — лише коли рядів кілька */}
          {series.length > 1 && (
            <Stack direction="row" spacing={2}>
              {series.map((s) => (
                <SeriesKey key={s.key} series={s} />
              ))}
            </Stack>
          )}
        </Stack>
        <Box sx={{ height: 240 }}>
          <ResponsiveContainer width="100%" height="100%">
            {children}
          </ResponsiveContainer>
        </Box>
      </CardContent>
    </Card>
  )
}

function SeriesKey({ series, value }: { series: Series; value?: number }) {
  return (
    <Stack direction="row" spacing={0.75} sx={{ alignItems: 'center' }}>
      <Box sx={{ width: 12, height: 3, borderRadius: 1, bgcolor: series.color }} />
      <Typography variant="body2">
        {series.label}
        {value !== undefined && `: ${value}`}
      </Typography>
    </Stack>
  )
}

function DayTooltip({ day, series }: { day: DailyActivityDto; series: Series[] }) {
  return (
    <Paper variant="outlined" sx={{ px: 1.5, py: 1 }}>
      <Typography variant="body2" sx={{ fontWeight: 600 }}>
        {formatFullDay(day.date)}
      </Typography>
      {series.map((s) => (
        <SeriesKey key={s.key} series={s} value={day[s.key]} />
      ))}
    </Paper>
  )
}
