import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { authApi, type LoginRequest, type RegisterRequest } from '../../api/auth'
import { refreshSession } from '../../api/client'
import { sessionHint, tokenStore } from '../../api/tokenStore'
import type { AuthResponse } from '../../api/types'
import { AuthContext, type AuthContextValue, type AuthStatus } from './AuthContext'
import type { CurrentUser } from './types'

/** Канал між вкладками: вихід в одній вкладці завершує сесію в усіх. */
const CHANNEL_NAME = 'culinarysocial.auth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [status, setStatus] = useState<AuthStatus>(() => (sessionHint.get() ? 'loading' : 'guest'))
  const [user, setUser] = useState<CurrentUser | null>(null)

  const applySession = useCallback((data: AuthResponse) => {
    tokenStore.set(data.accessToken)
    sessionHint.set(true)
    setUser(data.user)
    setStatus('authenticated')
    return data
  }, [])

  const clearSession = useCallback(() => {
    tokenStore.set(null)
    sessionHint.set(false)
    setUser(null)
    setStatus('guest')
    queryClient.clear() // дані попереднього користувача не мають «просочитися»
  }, [queryClient])

  // Відновлення сесії з refresh cookie при завантаженні сторінки
  useEffect(() => {
    if (!sessionHint.get()) return
    let cancelled = false
    refreshSession()
      .then((data) => {
        if (!cancelled) applySession(data)
      })
      .catch(() => {
        if (!cancelled) clearSession()
      })
    return () => {
      cancelled = true
    }
  }, [applySession, clearSession])

  // Refresh не вдався під час роботи (сесію відкликано) → стан гостя
  useEffect(() => tokenStore.onSessionEnded(clearSession), [clearSession])

  // Синхронізація виходу між вкладками
  useEffect(() => {
    if (typeof BroadcastChannel === 'undefined') return
    const channel = new BroadcastChannel(CHANNEL_NAME)
    channel.onmessage = (event: MessageEvent<string>) => {
      if (event.data === 'logout') clearSession()
    }
    return () => channel.close()
  }, [clearSession])

  const login = useCallback(
    (body: LoginRequest) => authApi.login(body).then(applySession),
    [applySession],
  )
  const register = useCallback(
    (body: RegisterRequest) => authApi.register(body).then(applySession),
    [applySession],
  )
  const googleSignIn = useCallback(
    (idToken: string, restoreAccount?: boolean) => authApi.google(idToken, restoreAccount).then(applySession),
    [applySession],
  )

  const logout = useCallback(async () => {
    try {
      await authApi.logout()
    } finally {
      clearSession()
      if (typeof BroadcastChannel !== 'undefined') {
        const channel = new BroadcastChannel(CHANNEL_NAME)
        channel.postMessage('logout')
        channel.close()
      }
    }
  }, [clearSession])

  const reloadUser = useCallback(async () => {
    setUser(await authApi.me())
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({ status, user, login, register, googleSignIn, logout, reloadUser, setUser }),
    [status, user, login, register, googleSignIn, logout, reloadUser],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
