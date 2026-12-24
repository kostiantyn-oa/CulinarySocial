import Chip from '@mui/material/Chip'
import FormHelperText from '@mui/material/FormHelperText'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { ChefSpecialization } from '../../api/types'
import { MAX_SPECIALIZATIONS, SPECIALIZATIONS, SPECIALIZATION_LABELS } from './chefLabels'

interface SpecializationPickerProps {
  value: ChefSpecialization[]
  onChange: (value: ChefSpecialization[]) => void
  error?: string
}

/** До трьох спеціалізацій: після третьої решта недоступна, доки не знято одну з вибраних. */
export function SpecializationPicker({ value, onChange, error }: SpecializationPickerProps) {
  const full = value.length >= MAX_SPECIALIZATIONS
  return (
    <div>
      <Typography variant="body2" id="specializations-label" sx={{ mb: 1 }}>
        Спеціалізація ({value.length} із {MAX_SPECIALIZATIONS})
      </Typography>
      <Stack direction="row" spacing={1} useFlexGap role="group" aria-labelledby="specializations-label" sx={{ flexWrap: 'wrap' }}>
        {SPECIALIZATIONS.map((s) => {
          const selected = value.includes(s)
          return (
            <Chip
              key={s}
              label={SPECIALIZATION_LABELS[s]}
              color={selected ? 'primary' : 'default'}
              variant={selected ? 'filled' : 'outlined'}
              aria-pressed={selected}
              disabled={!selected && full}
              onClick={() => onChange(selected ? value.filter((x) => x !== s) : [...value, s])}
            />
          )
        })}
      </Stack>
      {error && <FormHelperText error>{error}</FormHelperText>}
    </div>
  )
}
