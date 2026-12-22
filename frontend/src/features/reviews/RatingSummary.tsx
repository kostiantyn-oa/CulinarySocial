import Box from '@mui/material/Box'
import ButtonBase from '@mui/material/ButtonBase'
import LinearProgress from '@mui/material/LinearProgress'
import Rating from '@mui/material/Rating'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { ReviewSummaryDto } from '../../api/types'
import { plural } from '../../lib/plural'
import { formatAverage, ratingsLabel } from './reviewLabels'

interface RatingSummaryProps {
  summary: ReviewSummaryDto
  /** Активний фільтр за зірками */
  selected: number | undefined
  onSelect: (rating: number | undefined) => void
}

/** Середня оцінка + розподіл; клік по рядку фільтрує список (повторний клік — знімає фільтр). */
export function RatingSummary({ summary, selected, onSelect }: RatingSummaryProps) {
  return (
    <Stack spacing={2}>
      <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
        <Typography component="p" sx={{ fontSize: '3rem', fontWeight: 700, lineHeight: 1 }}>
          {summary.count > 0 ? formatAverage(summary.average) : '—'}
        </Typography>
        <div>
          <Rating value={summary.average} precision={0.1} readOnly aria-label={`Середня оцінка ${formatAverage(summary.average)} з 5`} />
          <Typography variant="body2" color="text.secondary">
            {summary.count > 0 ? ratingsLabel(summary.count) : 'Ще немає оцінок'}
          </Typography>
        </div>
      </Stack>

      <Stack spacing={0.5} component="ul" sx={{ listStyle: 'none', p: 0, m: 0 }}>
        {summary.distribution.map((bucket) => {
          const percent = summary.count === 0 ? 0 : (bucket.count / summary.count) * 100
          const active = selected === bucket.rating
          return (
            <li key={bucket.rating}>
              <ButtonBase
                onClick={() => onSelect(active ? undefined : bucket.rating)}
                disabled={bucket.count === 0 && !active}
                aria-pressed={active}
                aria-label={`${bucket.rating} ${plural(bucket.rating, ['зірка', 'зірки', 'зірок'])}: ${bucket.count}. ${active ? 'Зняти фільтр' : 'Показати лише ці відгуки'}`}
                sx={{
                  width: '100%',
                  display: 'grid',
                  gridTemplateColumns: '2.5rem 1fr 2.5rem',
                  alignItems: 'center',
                  gap: 1,
                  px: 1,
                  py: 0.5,
                  borderRadius: 1,
                  bgcolor: active ? 'action.selected' : undefined,
                  '&:hover': { bgcolor: 'action.hover' },
                }}
              >
                <Typography variant="body2" sx={{ textAlign: 'left' }}>
                  {bucket.rating} ★
                </Typography>
                <LinearProgress variant="determinate" value={percent} color="warning" sx={{ height: 8, borderRadius: 4 }} />
                <Box component="span" sx={{ typography: 'body2', color: 'text.secondary', textAlign: 'right' }}>
                  {bucket.count}
                </Box>
              </ButtonBase>
            </li>
          )
        })}
      </Stack>
    </Stack>
  )
}
