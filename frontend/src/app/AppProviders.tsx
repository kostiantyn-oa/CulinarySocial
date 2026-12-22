import type { ReactNode } from 'react'
import { GoogleOAuthProvider } from '@react-oauth/google'
import { QueryClientProvider } from '@tanstack/react-query'
import { NotifyProvider } from '../components/notify/NotifyProvider'
import { AuthProvider } from '../features/auth/AuthProvider'
import { googleClientId } from '../features/auth/googleConfig'
import { ThemeSync } from '../features/settings/ThemeSync'
import { ThemeSettingsProvider } from '../theme/ThemeSettingsProvider'
import { queryClient } from './queryClient'

/** Усі глобальні провайдери. */
export function AppProviders({ children }: { children: ReactNode }) {
  const app = (
    <QueryClientProvider client={queryClient}>
      <ThemeSettingsProvider>
        <NotifyProvider>
          <AuthProvider>
            <ThemeSync />
            {children}
          </AuthProvider>
        </NotifyProvider>
      </ThemeSettingsProvider>
    </QueryClientProvider>
  )

  // Google Identity Services: лише Client ID, схема з ID-токеном (без client secret)
  return googleClientId ? (
    <GoogleOAuthProvider clientId={googleClientId} locale="uk">
      {app}
    </GoogleOAuthProvider>
  ) : (
    app
  )
}
