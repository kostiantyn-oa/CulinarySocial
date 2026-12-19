import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'

export default function ForbiddenPage() {
  useDocumentTitle('Доступ заборонено')
  return (
    <Box sx={{ textAlign: 'center', py: 8 }}>
      <Typography variant="h2" component="p" sx={{ fontWeight: 700 }}>
        403
      </Typography>
      <Typography variant="h5" component="h1" gutterBottom>
        Доступ заборонено
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Для цієї сторінки потрібна інша роль.
      </Typography>
      <Button variant="contained" component={RouterLink} to="/">
        На головну
      </Button>
    </Box>
  )
}
