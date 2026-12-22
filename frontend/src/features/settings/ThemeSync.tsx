import { useEffect, useRef, useState } from 'react'
import { meApi } from '../../api/me'
import type { ServerAccentColor, ServerThemeMode } from '../../api/types'
import type { ModePreference } from '../../theme/ThemeSettingsContext'
import type { AccentColor } from '../../theme/types'
import { useThemeSettings } from '../../theme/useThemeSettings'
import { useAuth } from '../auth/useAuth'

const toServerMode = (p: ModePreference): ServerThemeMode => (p === 'system' ? 'System' : p === 'dark' ? 'Dark' : 'Light')
const fromServerMode = (m: ServerThemeMode): ModePreference => (m === 'System' ? 'system' : m === 'Dark' ? 'dark' : 'light')
const toServerAccent = (a: AccentColor) => (a.charAt(0).toUpperCase() + a.slice(1)) as ServerAccentColor
const fromServerAccent = (a: ServerAccentColor) => a.toLowerCase() as AccentColor

/**
 * Синхронізація вигляду з профілем (специфікація: «для авторизованих — ще й у профілі»).
 * Після входу тема береться з профілю; якщо її там ще немає — туди зберігається поточна з браузера.
 * Далі кожна зміна (футер чи налаштування) зберігається в профіль. Нічого не рендерить.
 */
export function ThemeSync() {
  const { status, user } = useAuth()
  const { modePreference, accent, setModePreference, setAccent } = useThemeSettings()
  const [syncedFor, setSyncedFor] = useState<string | null>(null)
  const lastSent = useRef<string | null>(null)
  const userId = status === 'authenticated' ? (user?.id ?? null) : null

  // 1) Після входу — прочитати тему з профілю
  useEffect(() => {
    if (!userId) return
    let cancelled = false
    meApi
      .settings()
      .then((s) => {
        if (cancelled) return
        if (s.isSaved) {
          const preference = fromServerMode(s.themeMode)
          const serverAccent = fromServerAccent(s.accentColor)
          lastSent.current = `${preference}|${serverAccent}`
          setModePreference(preference)
          setAccent(serverAccent)
        } else {
          lastSent.current = null // у профілі порожньо — збережемо поточну
        }
        setSyncedFor(userId)
      })
      .catch(() => {
        // не вдалося — тема лишається локальною, нічого страшного
      })
    return () => {
      cancelled = true
    }
  }, [userId, setModePreference, setAccent])

  // 2) Зміни після синхронізації — у профіль
  useEffect(() => {
    if (!userId || syncedFor !== userId) return
    const key = `${modePreference}|${accent}`
    if (key === lastSent.current) return
    lastSent.current = key
    void meApi.updateSettings({ themeMode: toServerMode(modePreference), accentColor: toServerAccent(accent) }).catch(() => {
      lastSent.current = null // спробуємо при наступній зміні
    })
  }, [userId, syncedFor, modePreference, accent])

  return null
}
