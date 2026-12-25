import Button from '@mui/material/Button'
import { useRouteError } from 'react-router-dom'
import { StatusPage } from '../components/StatusPage'
import { useDocumentTitle } from './useDocumentTitle'

/** Файл сторінки не завантажився: сайт оновили, поки вкладка була відкрита, або зник інтернет */
const isChunkError = (error: unknown) => error instanceof Error && /dynamically imported module|module script|preload/i.test(error.message)

/** Аварійна сторінка, якщо під час показу сталася помилка. Подробиці бачить лише розробник. */
export function RouteErrorPage() {
  const error = useRouteError()
  useDocumentTitle('Щось пішло не так')
  const details = import.meta.env.DEV && error instanceof Error ? error.message : null

  return (
    <StatusPage
      title={isChunkError(error) ? 'Сторінка не завантажилася' : 'Щось пішло не так'}
      text={
        <>
          {isChunkError(error) ? "Можливо, сайт щойно оновився або зник зв'язок. Оновіть сторінку." : 'Сталася помилка на сторінці. Оновіть її або поверніться на головну.'}
          {details && <pre style={{ whiteSpace: 'pre-wrap', fontSize: '0.8rem' }}>{details}</pre>}
        </>
      }
    >
      <Button variant="contained" onClick={() => window.location.reload()}>
        Оновити сторінку
      </Button>
      {/* звичайне посилання, а не перехід у застосунку: він може бути в зламаному стані */}
      <Button variant="outlined" href="/">
        На головну
      </Button>
    </StatusPage>
  )
}
