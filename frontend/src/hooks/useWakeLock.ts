import { useEffect, useState } from 'react'

export type WakeLockState = 'active' | 'inactive' | 'unsupported'

/**
 * Поки компонент на екрані, телефон не гасить екран (Screen Wake Lock API).
 * Браузер сам знімає блокування, коли вкладку згортають, тому після повернення просимо його знову.
 */
export function useWakeLock(): WakeLockState {
  const [state, setState] = useState<WakeLockState>(() => ('wakeLock' in navigator ? 'inactive' : 'unsupported'))

  useEffect(() => {
    if (!('wakeLock' in navigator)) return
    let lock: WakeLockSentinel | null = null
    let closed = false

    const acquire = async () => {
      if (document.visibilityState !== 'visible') return
      try {
        const next = await navigator.wakeLock.request('screen')
        if (closed) return void next.release()
        lock = next
        setState('active')
        next.addEventListener('release', () => {
          if (!closed) setState('inactive')
        })
      } catch {
        // відмовила система, наприклад у режимі енергозбереження — готувати можна й так
        if (!closed) setState('inactive')
      }
    }
    const onVisible = () => void acquire()

    void acquire()
    document.addEventListener('visibilitychange', onVisible)
    return () => {
      closed = true
      document.removeEventListener('visibilitychange', onVisible)
      void lock?.release()
    }
  }, [])

  return state
}
