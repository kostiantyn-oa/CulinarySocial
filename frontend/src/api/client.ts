import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios'
import { sessionHint, tokenStore } from './tokenStore'
import type { AuthResponse } from './types'

/** Клієнт API: запити йдуть на /api, Vite проксіює їх на бекенд (один origin → cookie працюють). */
export const api = axios.create({
  baseURL: '/api',
  withCredentials: true,
})

api.interceptors.request.use((config) => {
  const token = tokenStore.get()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// ---------- Оновлення сесії ----------

/** Ендпоїнти, де 401 означає «невірні дані», а не «токен сплив» — їх не повторюємо. */
const NO_REFRESH_URLS = ['/auth/login', '/auth/register', '/auth/google', '/auth/refresh', '/auth/logout']

let refreshPromise: Promise<AuthResponse> | null = null

const delay = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

async function doRefresh(): Promise<AuthResponse> {
  try {
    const { data } = await api.post<AuthResponse>('/auth/refresh')
    return data
  } catch (error) {
    // Інша вкладка могла щойно оновити сесію: cookie вже новий, тож одна повторна спроба
    if (error instanceof AxiosError && error.response?.status === 401) {
      await delay(400)
      const { data } = await api.post<AuthResponse>('/auth/refresh')
      return data
    }
    throw error
  }
}

/**
 * Новий access token за refresh cookie. Single-flight: кілька одночасних 401 (або подвійний
 * рендер StrictMode) дають ОДИН запит refresh — інакше ротація токена «з'їла» б паралельні запити.
 */
export function refreshSession(): Promise<AuthResponse> {
  refreshPromise ??= doRefresh()
    .then((data) => {
      tokenStore.set(data.accessToken)
      sessionHint.set(true)
      return data
    })
    .finally(() => {
      refreshPromise = null
    })
  return refreshPromise
}

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean }

api.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    if (!(error instanceof AxiosError) || error.response?.status !== 401 || !error.config) {
      throw error
    }

    const config = error.config as RetriableConfig
    const url = config.url ?? ''
    if (config._retried || NO_REFRESH_URLS.some((u) => url.startsWith(u)) || !tokenStore.get()) {
      throw error
    }

    // Access token сплив → оновлюємо сесію і повторюємо запит один раз
    config._retried = true
    try {
      await refreshSession()
    } catch {
      sessionHint.set(false)
      tokenStore.notifySessionEnded()
      throw error
    }
    return api(config)
  },
)
