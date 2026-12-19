import { useEffect, useState } from 'react'
import Chip from '@mui/material/Chip'

type Status = { state: 'loading' } | { state: 'ok'; serverTime: string } | { state: 'error' }

/** Перевіряє зв'язок фронтенд → проксі Vite → бекенд (GET /api/health). */
export function ApiStatus() {
  const [status, setStatus] = useState<Status>({ state: 'loading' })

  useEffect(() => {
    const controller = new AbortController()
    fetch('/api/health', { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error(String(response.status))
        const data = (await response.json()) as { status: string; serverTimeUtc: string }
        setStatus({ state: 'ok', serverTime: new Date(data.serverTimeUtc).toLocaleTimeString('uk-UA') })
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          console.warn('API недоступний', error)
          setStatus({ state: 'error' })
        }
      })
    return () => controller.abort()
  }, [])

  switch (status.state) {
    case 'loading':
      return <Chip size="small" label="API: перевірка…" />
    case 'ok':
      return <Chip size="small" color="success" label={`API працює · час сервера ${status.serverTime}`} />
    case 'error':
      return <Chip size="small" color="error" label="API недоступний — запустіть бекенд" />
  }
}
