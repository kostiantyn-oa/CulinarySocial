import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import type { SanctionType } from '../../api/types'
import { SANCTION_LABELS } from './moderationLabels'
import { MAX_DAYS, type SanctionDraft } from './sanctionDraft'

const TYPES: SanctionType[] = ['Warning', 'TemporaryBlock', 'PermanentBlock']

interface SanctionFieldsProps {
  value: SanctionDraft
  onChange: (value: SanctionDraft) => void
  /** Чи є пункт «Без санкції» */
  optional: boolean
}

export function SanctionFields({ value, onChange, optional }: SanctionFieldsProps) {
  return (
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
      <TextField
        select
        fullWidth
        label={optional ? 'Санкція для автора' : 'Санкція'}
        value={value.type}
        onChange={(e) => onChange({ ...value, type: e.target.value as SanctionDraft['type'] })}
      >
        {optional && <MenuItem value="None">Без санкції</MenuItem>}
        {TYPES.map((type) => (
          <MenuItem key={type} value={type}>
            {SANCTION_LABELS[type]}
          </MenuItem>
        ))}
      </TextField>
      {value.type === 'TemporaryBlock' && (
        <TextField
          label="Днів"
          type="number"
          value={value.days}
          onChange={(e) => onChange({ ...value, days: e.target.value })}
          sx={{ width: { sm: 140 }, flexShrink: 0 }}
          slotProps={{ htmlInput: { min: 1, max: MAX_DAYS } }}
        />
      )}
    </Stack>
  )
}
