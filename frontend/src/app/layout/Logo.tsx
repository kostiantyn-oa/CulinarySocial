import RestaurantMenu from '@mui/icons-material/RestaurantMenu'
import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import { APP_NAME } from '../config'

export function Logo() {
  return (
    <Box
      component={RouterLink}
      to="/"
      aria-label={`${APP_NAME} — головна`}
      sx={{ display: 'flex', alignItems: 'center', gap: 1, color: 'text.primary', textDecoration: 'none', flexShrink: 0 }}
    >
      <Box
        sx={{
          width: 32,
          height: 32,
          borderRadius: 1,
          bgcolor: 'primary.main',
          color: 'primary.contrastText',
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <RestaurantMenu fontSize="small" />
      </Box>
      <Typography variant="h6" component="span" sx={{ fontWeight: 700, display: { xs: 'none', sm: 'block' } }}>
        {APP_NAME}
      </Typography>
    </Box>
  )
}
