import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'

export default function NotFoundPage() {
  useDocumentTitle('Сторінку не знайдено')
  return (
    <Box sx={{ textAlign: 'center', py: 8 }}>
      <Typography variant="h2" component="p" sx={{ fontWeight: 700 }}>
        404
      </Typography>
      <Typography variant="h5" component="h1" gutterBottom>
        Сторінку не знайдено
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Можливо, рецепт видалено або посилання містить помилку.
      </Typography>
      <Button variant="contained" component={RouterLink} to="/">
        На головну
      </Button>
    </Box>
  )
}
