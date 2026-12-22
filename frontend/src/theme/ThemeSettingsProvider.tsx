import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import CssBaseline from '@mui/material/CssBaseline'
import useMediaQuery from '@mui/material/useMediaQuery'
import { ThemeProvider } from '@mui/material/styles'
import { createAppTheme } from './theme'
import { ThemeSettingsContext, type ModePreference, type ThemeSettings } from './ThemeSettingsContext'
import { ACCENT_COLORS, THEME_MODES, type AccentColor, type ThemeMode } from './types'

const STORAGE_KEY = 'culinarysocial.theme'

interface StoredTheme {
  mode?: ThemeMode
  accent?: AccentColor
}

function readStored(): StoredTheme {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) return {}
    const parsed = JSON.parse(raw) as Record<string, unknown>
    return {
      mode: THEME_MODES.find((m) => m === parsed.mode),
      accent: ACCENT_COLORS.find((a) => a === parsed.accent),
    }
  } catch {
    return {}
  }
}

function writeStored(value: StoredTheme) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(value))
  } catch {
    // приватний режим або заборонене сховище — просто не зберігаємо
  }
}

/**
 * Режим і акцент. Перший візит — режим із системи; після вибору — з localStorage.
 * Для авторизованих вибір додатково синхронізується з профілем (UserSettings) — див. ThemeSync.
 */
export function ThemeSettingsProvider({ children }: { children: ReactNode }) {
  const prefersDark = useMediaQuery('(prefers-color-scheme: dark)', { noSsr: true })
  const [stored, setStored] = useState<StoredTheme>(readStored)

  const mode: ThemeMode = stored.mode ?? (prefersDark ? 'dark' : 'light')
  const accent: AccentColor = stored.accent ?? 'mono'

  useEffect(() => {
    writeStored(stored)
  }, [stored])

  const setMode = useCallback((value: ThemeMode) => setStored((s) => ({ ...s, mode: value })), [])
  const setAccent = useCallback((value: AccentColor) => setStored((s) => ({ ...s, accent: value })), [])
  const toggleMode = useCallback(
    () => setStored((s) => ({ ...s, mode: mode === 'dark' ? 'light' : 'dark' })),
    [mode],
  )

  const setModePreference = useCallback(
    (preference: ModePreference) => setStored((s) => ({ ...s, mode: preference === 'system' ? undefined : preference })),
    [],
  )

  const settings = useMemo<ThemeSettings>(
    () => ({
      mode,
      accent,
      isModeExplicit: stored.mode !== undefined,
      setMode,
      toggleMode,
      setAccent,
      modePreference: stored.mode ?? 'system',
      setModePreference,
    }),
    [mode, accent, stored.mode, setMode, toggleMode, setAccent, setModePreference],
  )

  const theme = useMemo(() => createAppTheme(mode, accent), [mode, accent])

  return (
    <ThemeSettingsContext.Provider value={settings}>
      <ThemeProvider theme={theme}>
        <CssBaseline enableColorScheme />
        {children}
      </ThemeProvider>
    </ThemeSettingsContext.Provider>
  )
}
