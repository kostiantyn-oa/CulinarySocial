import { createTheme, type Theme } from '@mui/material/styles'
import type { AccentColor, ThemeMode } from './types'

/** Нейтральні тони: у всіх сірих R = G = B (без жовтизни чи синизни). */
const NEUTRALS = {
  light: {
    background: '#FFFFFF',
    paper: '#FFFFFF',
    textPrimary: '#000000',
    textSecondary: '#525252',
    divider: '#E5E5E5',
  },
  dark: {
    background: '#000000',
    paper: '#0F0F0F',
    textPrimary: '#FFFFFF',
    textSecondary: '#A3A3A3',
    divider: '#262626',
  },
} as const

/** Акценти: колір + колір тексту на ньому. Монохром інвертується разом із режимом. */
function getAccent(accent: AccentColor, mode: ThemeMode) {
  switch (accent) {
    case 'mono':
      return mode === 'light'
        ? { main: '#000000', contrastText: '#FFFFFF' }
        : { main: '#FFFFFF', contrastText: '#000000' }
    case 'purple':
      return { main: '#7C3AED', contrastText: '#FFFFFF' }
    case 'yellow':
      return { main: '#EAB308', contrastText: '#000000' } // текст на жовтому завжди чорний
    case 'green':
      return { main: '#16A34A', contrastText: '#FFFFFF' }
  }
}

/** Колір-зразок для перемикача акцентів (монохром показуємо як колір основного тексту). */
export function getAccentSwatch(accent: AccentColor, mode: ThemeMode) {
  return getAccent(accent, mode).main
}

const RADIUS = 4

/** Найбільша ширина вмісту: на великих екранах обабіч лишається повітря, а рядки не розтягуються */
const PAGE_WIDTH = 1392

export function createAppTheme(mode: ThemeMode, accent: AccentColor): Theme {
  const n = NEUTRALS[mode]
  const primary = getAccent(accent, mode)
  // Жовтий текст на білому фоні нечитабельний (контраст ~1.9:1), тому в світлому режимі
  // текстові елементи з жовтим акцентом (посилання, текстові кнопки, активні вкладки) — чорні.
  const accentOnSurface = accent === 'yellow' && mode === 'light' ? n.textPrimary : primary.main
  const border = `1px solid ${n.divider}`

  const { breakpoints } = createTheme()

  return createTheme({
    palette: {
      mode,
      primary,
      secondary: { main: n.textSecondary, contrastText: n.background },
      background: { default: n.background, paper: n.paper },
      text: { primary: n.textPrimary, secondary: n.textSecondary },
      divider: n.divider,
    },
    shape: { borderRadius: RADIUS },
    typography: {
      fontFamily: '"Segoe UI", system-ui, -apple-system, Roboto, "Helvetica Neue", Arial, sans-serif',
      button: { textTransform: 'none', fontWeight: 600 },
      h1: { fontWeight: 700 },
      h2: { fontWeight: 700 },
      h3: { fontWeight: 700 },
      h4: { fontWeight: 700 },
      h5: { fontWeight: 600 },
      h6: { fontWeight: 600 },
    },
    components: {
      MuiCssBaseline: {
        styleOverrides: { body: { backgroundColor: n.background } },
      },
      // Поля сторінки: ростуть разом з екраном; спільні для шапки, вмісту й футера, тож вони на одній лінії
      MuiContainer: {
        defaultProps: { maxWidth: false },
        styleOverrides: {
          root: {
            maxWidth: PAGE_WIDTH,
            paddingInline: 16,
            [breakpoints.up('sm')]: { paddingInline: 24 },
            [breakpoints.up('md')]: { paddingInline: 32 },
            [breakpoints.up('lg')]: { maxWidth: PAGE_WIDTH + 2 * 48, paddingInline: 48 },
          },
        },
      },
      // Пласка форма: без тіней, межі рамкою 1px
      MuiPaper: {
        defaultProps: { elevation: 0 },
        styleOverrides: { root: { backgroundImage: 'none' } },
      },
      MuiCard: {
        defaultProps: { variant: 'outlined' },
      },
      MuiPopover: {
        styleOverrides: { paper: { border } },
      },
      MuiDialog: {
        styleOverrides: { paper: { border } },
      },
      MuiAppBar: {
        defaultProps: { elevation: 0, color: 'inherit' },
        styleOverrides: {
          root: { backgroundColor: n.background, borderBottom: border },
        },
      },
      MuiButton: {
        defaultProps: { disableElevation: true },
        styleOverrides: {
          root: {
            variants: [
              { props: { variant: 'text', color: 'primary' }, style: { color: accentOnSurface } },
              { props: { variant: 'outlined', color: 'primary' }, style: { color: accentOnSurface } },
            ],
          },
        },
      },
      MuiLink: {
        styleOverrides: {
          root: { color: accentOnSurface, textDecorationColor: primary.main },
        },
      },
      MuiTab: {
        styleOverrides: {
          root: { textTransform: 'none', fontWeight: 600, '&.Mui-selected': { color: accentOnSurface } },
        },
      },
      // Чипи MUI за замовчуванням круглі — робимо 4px
      MuiChip: {
        styleOverrides: { root: { borderRadius: RADIUS } },
      },
      // Аватари квадратні з 4px
      MuiAvatar: {
        defaultProps: { variant: 'rounded' },
        styleOverrides: { rounded: { borderRadius: RADIUS } },
      },
      MuiTooltip: {
        styleOverrides: { tooltip: { borderRadius: RADIUS } },
      },
    },
  })
}
