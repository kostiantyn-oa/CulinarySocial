import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Grid from '@mui/material/Grid'
import Typography from '@mui/material/Typography'

export interface Metric {
  label: string
  value: number | string
  /** Рядки під числом: порівняння з минулим періодом, уточнення */
  notes?: string[]
}

/** Плитки з числами: по дві в ряд на телефоні, до чотирьох на широкому екрані. */
export function MetricTiles({ metrics }: { metrics: Metric[] }) {
  return (
    <Grid container spacing={2}>
      {metrics.map((metric) => (
        <Grid key={metric.label} size={{ xs: 6, md: metrics.length === 3 ? 4 : 3 }}>
          <Card sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="body2" color="textSecondary">
                {metric.label}
              </Typography>
              <Typography variant="h4" component="p" sx={{ overflowWrap: 'anywhere' }}>
                {typeof metric.value === 'number' ? metric.value.toLocaleString('uk-UA') : metric.value}
              </Typography>
              {metric.notes?.map((note) => (
                <Typography key={note} variant="body2" color="textSecondary">
                  {note}
                </Typography>
              ))}
            </CardContent>
          </Card>
        </Grid>
      ))}
    </Grid>
  )
}
