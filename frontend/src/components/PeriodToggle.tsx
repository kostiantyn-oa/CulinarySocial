import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import type { StatsDays } from '../api/types'
import { PERIODS } from './periods'

/** Вибір періоду статистики: 7, 30 або 90 днів. */
export function PeriodToggle({ value, onChange }: { value: StatsDays; onChange: (days: StatsDays) => void }) {
  return (
    <ToggleButtonGroup exclusive size="small" value={value} aria-label="Період" onChange={(_, next: StatsDays | null) => next && onChange(next)}>
      {PERIODS.map((days) => (
        <ToggleButton key={days} value={days} sx={{ textTransform: 'none', px: 2 }}>
          {days} днів
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  )
}
