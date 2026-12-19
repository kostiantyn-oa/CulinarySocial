/**
 * Access token живе лише в пам'яті (не в localStorage): скрипт, впроваджений через XSS,
 * не знайде його у сховищі, а після закриття вкладки токен зникає.
 * Довгу сесію тримає refresh token у httpOnly cookie, недоступний JavaScript.
 */
let accessToken: string | null = null

type Listener = () => void
const sessionEndedListeners = new Set<Listener>()

export const tokenStore = {
  get: () => accessToken,
  set: (token: string | null) => {
    accessToken = token
  },
  /** Підписка на «сесія завершилась» (refresh не вдався) — AuthProvider переводить у стан гостя. */
  onSessionEnded: (listener: Listener) => {
    sessionEndedListeners.add(listener)
    return () => {
      sessionEndedListeners.delete(listener)
    }
  },
  notifySessionEnded: () => {
    accessToken = null
    sessionEndedListeners.forEach((listener) => listener())
  },
}

/**
 * Прапорець «у браузері, ймовірно, є сесія». Не секрет — лише щоб гість при кожному
 * завантаженні сторінки не отримував зайвий 401 від /auth/refresh.
 */
const HAS_SESSION_KEY = 'culinarysocial.hasSession'

export const sessionHint = {
  get: () => {
    try {
      return localStorage.getItem(HAS_SESSION_KEY) === '1'
    } catch {
      return false
    }
  },
  set: (value: boolean) => {
    try {
      if (value) localStorage.setItem(HAS_SESSION_KEY, '1')
      else localStorage.removeItem(HAS_SESSION_KEY)
    } catch {
      // сховище недоступне — нічого страшного
    }
  },
}
