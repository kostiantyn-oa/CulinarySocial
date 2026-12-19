import type { ReactNode } from 'react'
import { ThemeSettingsProvider } from '../theme/ThemeSettingsProvider'

/** Усі глобальні провайдери. Далі тут з'являться React Query, автентифікація, Google OAuth. */
export function AppProviders({ children }: { children: ReactNode }) {
  return <ThemeSettingsProvider>{children}</ThemeSettingsProvider>
}
