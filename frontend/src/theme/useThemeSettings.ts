import { useContext } from 'react'
import { ThemeSettingsContext } from './ThemeSettingsContext'

export function useThemeSettings() {
  const context = useContext(ThemeSettingsContext)
  if (!context) {
    throw new Error('useThemeSettings має використовуватися всередині ThemeSettingsProvider')
  }
  return context
}
