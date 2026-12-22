import Box from '@mui/material/Box'
import FormControlLabel from '@mui/material/FormControlLabel'
import Radio from '@mui/material/Radio'
import RadioGroup from '@mui/material/RadioGroup'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { getAccentSwatch } from '../../theme/theme'
import type { ModePreference } from '../../theme/ThemeSettingsContext'
import { ACCENT_COLORS, ACCENT_LABELS } from '../../theme/types'
import { useThemeSettings } from '../../theme/useThemeSettings'

/** Режим і акцент; зміни одразу застосовуються і зберігаються в профіль (ThemeSync). */
export function AppearanceTab() {
  const { mode, modePreference, setModePreference, accent, setAccent } = useThemeSettings()

  return (
    <Stack spacing={3} sx={{ maxWidth: 720 }}>
      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0 }}>
        <Typography component="legend" variant="subtitle1">
          Режим
        </Typography>
        <RadioGroup row value={modePreference} onChange={(e) => setModePreference(e.target.value as ModePreference)}>
          <FormControlLabel value="system" control={<Radio />} label="Як у системі" />
          <FormControlLabel value="light" control={<Radio />} label="Світлий" />
          <FormControlLabel value="dark" control={<Radio />} label="Темний" />
        </RadioGroup>
      </Box>

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0 }}>
        <Typography component="legend" variant="subtitle1" gutterBottom>
          Акцентний колір
        </Typography>
        <RadioGroup row value={accent} onChange={(e) => setAccent(e.target.value as typeof accent)}>
          {ACCENT_COLORS.map((value) => (
            <FormControlLabel
              key={value}
              value={value}
              control={<Radio />}
              label={
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
                  <Box sx={{ width: 18, height: 18, borderRadius: 1, bgcolor: getAccentSwatch(value, mode), border: 1, borderColor: 'divider' }} />
                  <span>{ACCENT_LABELS[value]}</span>
                </Stack>
              }
            />
          ))}
        </RadioGroup>
      </Box>

      <Typography variant="body2" color="text.secondary">
        Вибір зберігається у вашому профілі — на іншому пристрої після входу сайт виглядатиме так само.
      </Typography>
    </Stack>
  )
}
