import { Suspense } from 'react'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import Container from '@mui/material/Container'
import { Outlet, ScrollRestoration } from 'react-router-dom'
import { EmailConfirmationBanner } from '../../features/auth/components/EmailConfirmationBanner'
import { Footer } from './Footer'
import { Header } from './Header'

/** Загальний каркас: шапка, вміст сторінки, футер. Сторінки вантажаться ліниво. */
export function AppLayout() {
  return (
    <Box sx={{ minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
      {/* При друці лишається тільки вміст сторінки (рецепт); шапка ховається сама — вона sticky */}
      <Header />
      <Box sx={{ displayPrint: 'none' }}>
        <EmailConfirmationBanner />
      </Box>
      <Container component="main" maxWidth="xl" sx={{ flexGrow: 1, py: { xs: 2, md: 4 } }}>
        <Suspense
          fallback={
            <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
              <CircularProgress aria-label="Завантаження" />
            </Box>
          }
        >
          <Outlet />
        </Suspense>
      </Container>
      <Box sx={{ displayPrint: 'none', mt: 'auto' }}>
        <Footer />
      </Box>
      <ScrollRestoration />
    </Box>
  )
}
