import { createContext } from 'react'
import type { AccentColor, ThemeMode } from './types'

export interface ThemeSettings {
  mode: ThemeMode
  accent: AccentColor
  /** true — режим обрано вручну; false — береться із системи (prefers-color-scheme) */
  isModeExplicit: boolean
  setMode: (mode: ThemeMode) => void
  toggleMode: () => void
  setAccent: (accent: AccentColor) => void
}

export const ThemeSettingsContext = createContext<ThemeSettings | null>(null)
