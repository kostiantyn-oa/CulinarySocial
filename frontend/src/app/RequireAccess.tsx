import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { AccessLevel, CurrentUser } from '../features/auth/types'
import { useAuth } from '../features/auth/useAuth'
import { hasRole, isModerator } from '../features/auth/useCurrentUser'
import { ForbiddenPage } from './lazyPages'

function hasAccess(user: CurrentUser, access: AccessLevel) {
  switch (access) {
    case 'public':
    case 'auth':
      return true
    case 'chef':
      return hasRole(user, 'Chef')
    case 'moderator':
      return isModerator(user)
    case 'admin':
      return hasRole(user, 'Admin')
  }
}

/**
 * Захист групи маршрутів. Гість → /login?returnUrl=…, недостатня роль → сторінка 403.
 * Це лише зручність інтерфейсу: справжній захист — атрибути [Authorize] на бекенді.
 */
export function RequireAccess({ access }: { access: AccessLevel }) {
  const { status, user } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Перевірка входу" />
      </Box>
    )
  }

  if (!user) {
    const returnUrl = location.pathname + location.search
    return <Navigate to={`/login?returnUrl=${encodeURIComponent(returnUrl)}`} replace />
  }

  if (!hasAccess(user, access)) {
    return <ForbiddenPage access={access} />
  }

  return <Outlet />
}
