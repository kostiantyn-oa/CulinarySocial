import { useState } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import MenuIcon from '@mui/icons-material/Menu'
import NotificationsOutlined from '@mui/icons-material/NotificationsOutlined'
import AppBar from '@mui/material/AppBar'
import Badge from '@mui/material/Badge'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Container from '@mui/material/Container'
import IconButton from '@mui/material/IconButton'
import Toolbar from '@mui/material/Toolbar'
import Tooltip from '@mui/material/Tooltip'
import { NavLink, Link as RouterLink } from 'react-router-dom'
import { useAuth } from '../../features/auth/useAuth'
import { hasRole } from '../../features/auth/useCurrentUser'
import { CreateMenu } from './CreateMenu'
import { HeaderSearch } from './HeaderSearch'
import { Logo } from './Logo'
import { MobileDrawer } from './MobileDrawer'
import { UserMenu } from './UserMenu'
import { ASSISTANT_LINK, SECTION_LINKS } from './navigation'

/**
 * Шапка: логотип, пошук, «Що приготувати?», «+ Створити», дзвіночок, меню аватара.
 * Розділи сайту — на широких екранах (lg+); вужче вони переходять у бургер-меню.
 * Гість бачить «Увійти» та «Реєстрація».
 */
export function Header() {
  const { status, user } = useAuth()
  const isChef = hasRole(user, 'Chef')
  const [drawerOpen, setDrawerOpen] = useState(false)
  const unreadCount = 0 // етап 9: GET /api/me/notifications/unread-count

  return (
    <AppBar position="sticky" sx={{ displayPrint: 'none' }}>
      <Container maxWidth="xl">
        <Toolbar disableGutters sx={{ gap: 2 }}>
          <IconButton
            edge="start"
            aria-label="Відкрити меню"
            onClick={() => setDrawerOpen(true)}
            sx={{ display: { lg: 'none' } }}
          >
            <MenuIcon />
          </IconButton>

          <Logo />

          <Box component="nav" aria-label="Розділи сайту" sx={{ display: { xs: 'none', lg: 'flex' }, gap: 0.5 }}>
            {SECTION_LINKS.map((link) => (
              <Button
                key={link.to}
                component={NavLink}
                to={link.to}
                color="inherit"
                sx={{
                  color: 'text.secondary',
                  position: 'relative',
                  '&:hover': { color: 'text.primary' },
                  whiteSpace: 'nowrap', // «Сети меню» не переноситься на ноутбуках
                  flexShrink: 0,
                  // активний розділ: основний колір тексту + лінія акцентом знизу
                  '&.active': { color: 'text.primary' },
                  '&.active::after': {
                    content: '""',
                    position: 'absolute',
                    left: 8,
                    right: 8,
                    bottom: -14,
                    height: 2,
                    bgcolor: 'primary.main',
                  },
                }}
              >
                {link.label}
              </Button>
            ))}
          </Box>

          <Box sx={{ flexGrow: 1, minWidth: 140, maxWidth: 560, display: { xs: 'none', md: 'block' } }}>
            <HeaderSearch />
          </Box>

          <Box sx={{ flexGrow: 1 }} />

          <Button
            component={RouterLink}
            to={ASSISTANT_LINK.to}
            startIcon={<AutoAwesomeOutlined />}
            sx={{ display: { xs: 'none', md: 'inline-flex' }, whiteSpace: 'nowrap', flexShrink: 0 }}
          >
            {ASSISTANT_LINK.label}
          </Button>

          {status === 'loading' ? null : user ? (
            <>
              <Box sx={{ display: { xs: 'none', md: 'block' } }}>
                <CreateMenu isChef={isChef} />
              </Box>
              <Tooltip title="Сповіщення">
                <IconButton component={RouterLink} to="/notifications" aria-label="Сповіщення">
                  <Badge badgeContent={unreadCount} color="primary" max={99}>
                    <NotificationsOutlined />
                  </Badge>
                </IconButton>
              </Tooltip>
              <UserMenu user={user} />
            </>
          ) : (
            <Box sx={{ display: 'flex', gap: 1 }}>
              <Button component={RouterLink} to="/login" color="inherit">
                Увійти
              </Button>
              <Button
                component={RouterLink}
                to="/register"
                variant="contained"
                sx={{ display: { xs: 'none', sm: 'inline-flex' } }}
              >
                Реєстрація
              </Button>
            </Box>
          )}
        </Toolbar>
      </Container>

      <MobileDrawer open={drawerOpen} onClose={() => setDrawerOpen(false)} user={user} isChef={isChef} />
    </AppBar>
  )
}
