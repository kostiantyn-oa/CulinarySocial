import DarkModeOutlined from '@mui/icons-material/DarkModeOutlined'
import LightModeOutlined from '@mui/icons-material/LightModeOutlined'
import Box from '@mui/material/Box'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import { getAccentSwatch } from './theme'
import { ACCENT_COLORS, ACCENT_LABELS } from './types'
import { useThemeSettings } from './useThemeSettings'

/** Перемикач режиму та акценту (у футері; пізніше — і в налаштуваннях). */
export function ThemeSwitcher() {
  const { mode, accent, toggleMode, setAccent } = useThemeSettings()
  const nextModeLabel = mode === 'dark' ? 'Світлий режим' : 'Темний режим'

  return (
    <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
      <Tooltip title={nextModeLabel}>
        <IconButton onClick={toggleMode} aria-label={nextModeLabel} size="small">
          {mode === 'dark' ? <LightModeOutlined fontSize="small" /> : <DarkModeOutlined fontSize="small" />}
        </IconButton>
      </Tooltip>
      <Stack direction="row" spacing={0.75} role="radiogroup" aria-label="Акцентний колір">
        {ACCENT_COLORS.map((value) => {
          const selected = value === accent
          return (
            <Tooltip key={value} title={ACCENT_LABELS[value]}>
              <Box
                component="button"
                type="button"
                role="radio"
                aria-checked={selected}
                aria-label={ACCENT_LABELS[value]}
                onClick={() => setAccent(value)}
                sx={{
                  width: 22,
                  height: 22,
                  p: 0,
                  cursor: 'pointer',
                  borderRadius: 1,
                  bgcolor: getAccentSwatch(value, mode),
                  border: 2,
                  borderColor: selected ? 'text.primary' : 'divider',
                  outlineOffset: 2,
                  boxShadow: (t) => (selected ? `inset 0 0 0 2px ${t.palette.background.default}` : 'none'),
                }}
              />
            </Tooltip>
          )
        })}
      </Stack>
    </Stack>
  )
}
