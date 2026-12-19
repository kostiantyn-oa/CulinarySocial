export type ThemeMode = 'light' | 'dark'
export type AccentColor = 'mono' | 'purple' | 'yellow' | 'green'

export const THEME_MODES: readonly ThemeMode[] = ['light', 'dark']
export const ACCENT_COLORS: readonly AccentColor[] = ['mono', 'purple', 'yellow', 'green']

export const ACCENT_LABELS: Record<AccentColor, string> = {
  mono: 'Монохром',
  purple: 'Фіолетовий',
  yellow: 'Жовтий',
  green: 'Зелений',
}
