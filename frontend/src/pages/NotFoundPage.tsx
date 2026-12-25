import Button from '@mui/material/Button'
import { Link as RouterLink } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { StatusPage } from '../components/StatusPage'

export default function NotFoundPage() {
  useDocumentTitle('Сторінку не знайдено')
  return (
    <StatusPage code="404" title="Сторінку не знайдено" text="Можливо, її видалили або в адресі помилка.">
      <Button variant="contained" component={RouterLink} to="/">
        На головну
      </Button>
      <Button variant="outlined" component={RouterLink} to="/recipes">
        До рецептів
      </Button>
    </StatusPage>
  )
}
