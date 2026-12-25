import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useTheme } from '@mui/material/styles'
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { countScale, formatDay, formatFullDay } from './chartFormat'

/** Кольори двох рядів, перевірені на розрізнюваність (зокрема для людей із дальтонізмом) окремо для кожного режиму. */
const PAIR = {
  light: ['#257de0', '#f47230'],
  dark: ['#338ced', '#e76624'],
} as const

type Day = { date: string }
type NumericKey<T> = { [K in keyof T]: T[K] extends number ? K : never }[keyof T] & string

export interface ChartSeries<T> {
  key: NumericKey<T>
  label: string
}

interface DailyChartProps<T extends Day> {
  title: string
  data: T[]
  /** Один ряд — стовпчики кольору акценту; два — лінії з легендою */
  series: [ChartSeries<T>] | [ChartSeries<T>, ChartSeries<T>]
  height?: number
}

/**
 * Графік кількостей за днями. Показники різного масштабу — окремими графіками, а не на двох осях:
 * переглядів у рази більше, ніж лайків, і на спільній шкалі лайки злилися б із нулем.
 */
export default function DailyChart<T extends Day>({ title, data, series, height = 240 }: DailyChartProps<T>) {
  const theme = useTheme()
  const single = series.length === 1
  const colored = series.map((s, i) => ({ ...s, color: single ? theme.palette.primary.main : PAIR[theme.palette.mode][i]! }))
  const valueOf = (day: T, key: string) => (day as unknown as Record<string, number>)[key] ?? 0

  const axis = { tick: { fill: theme.palette.text.secondary, fontSize: 12 }, tickLine: false, axisLine: { stroke: theme.palette.divider } }
  const common = [
    <CartesianGrid key="grid" vertical={false} stroke={theme.palette.divider} />,
    <XAxis key="x" dataKey="date" tickFormatter={formatDay} minTickGap={24} {...axis} />,
    <YAxis key="y" width={40} {...countScale(Math.max(0, ...data.flatMap((d) => series.map((s) => valueOf(d, s.key)))))} {...axis} axisLine={false} />,
    <Tooltip
      key="tip"
      isAnimationActive={false}
      cursor={single ? { fill: theme.palette.action.hover } : { stroke: theme.palette.text.secondary, strokeWidth: 1 }}
      content={({ active, payload }) => {
        const day = payload[0]?.payload as T | undefined
        if (!active || !day) return null
        return (
          <Paper variant="outlined" sx={{ px: 1.5, py: 1 }}>
            <Typography variant="body2" sx={{ fontWeight: 600 }}>
              {formatFullDay(day.date)}
            </Typography>
            {colored.map((s) => (
              <SeriesKey key={s.key} label={`${s.label}: ${valueOf(day, s.key)}`} color={s.color} />
            ))}
          </Paper>
        )
      }}
    />,
  ]
  const margin = { top: 8, right: 8, bottom: 0, left: 0 }

  return (
    <ChartCard
      title={title}
      height={height}
      // легенда — лише коли рядів кілька
      legend={!single && colored.map((s) => <SeriesKey key={s.key} label={s.label} color={s.color} />)}
    >
      {single ? (
        <BarChart data={data} margin={margin}>
          {common}
          <Bar dataKey={series[0].key} fill={theme.palette.primary.main} radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false} />
        </BarChart>
      ) : (
        <LineChart data={data} margin={margin}>
          {common}
          {colored.map((s) => (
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
      )}
    </ChartCard>
  )
}

function ChartCard({ title, legend, height, children }: { title: string; legend: ReactNode; height: number; children: ReactNode }) {
  return (
    <Card sx={{ height: '100%', minWidth: 0 }}>
      <CardContent>
        <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 1, mb: 2 }}>
          <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600 }}>
            {title}
          </Typography>
          {legend && (
            <Stack direction="row" spacing={2}>
              {legend}
            </Stack>
          )}
        </Stack>
        <Box sx={{ height }}>
          <ResponsiveContainer width="100%" height="100%">
            {children}
          </ResponsiveContainer>
        </Box>
      </CardContent>
    </Card>
  )
}

function SeriesKey({ label, color }: { label: string; color: string }) {
  return (
    <Stack direction="row" spacing={0.75} sx={{ alignItems: 'center' }}>
      <Box sx={{ width: 12, height: 3, borderRadius: 1, bgcolor: color }} />
      <Typography variant="body2">{label}</Typography>
    </Stack>
  )
}
