import { useState } from 'react'
import Avatar from '@mui/material/Avatar'
import Divider from '@mui/material/Divider'
import IconButton from '@mui/material/IconButton'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import Typography from '@mui/material/Typography'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { hasRole, isModerator } from '../../features/auth/useCurrentUser'
import type { CurrentUser } from '../../features/auth/types'
import { useAuth } from '../../features/auth/useAuth'

/** Меню аватара. */
export function UserMenu({ user }: { user: CurrentUser }) {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const close = () => setAnchor(null)
  const { logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = async () => {
    close()
    await logout()
    navigate('/', { replace: true })
  }

  const links = [
    { to: `/u/${user.userName}`, label: 'Мій профіль' },
    { to: '/feed', label: 'Стрічка' },
    { to: '/studio', label: 'Студія' },
    { to: '/collections', label: 'Мої колекції' },
    { to: '/my-versions', label: 'Мої версії рецептів' },
    { to: '/shopping-list', label: 'Список покупок' },
    ...(hasRole(user, 'Chef') ? [] : [{ to: '/verification', label: 'Стати кухарем' }]),
    { to: '/settings', label: 'Налаштування' },
  ]
  const staffLinks = [
    ...(isModerator(user) ? [{ to: '/moderation', label: 'Панель модерації' }] : []),
    ...(hasRole(user, 'Admin') ? [{ to: '/admin', label: 'Адмін-панель' }] : []),
  ]

  return (
    <>
      <IconButton onClick={(e) => setAnchor(e.currentTarget)} aria-label="Меню користувача" sx={{ p: 0.5 }}>
        <Avatar alt={user.displayName} src={user.avatarUrl ?? undefined} variant="rounded" sx={{ width: 32, height: 32 }}>
          {user.displayName.charAt(0).toUpperCase()}
        </Avatar>
      </IconButton>
      <Menu anchorEl={anchor} open={Boolean(anchor)} onClose={close}>
        <MenuItem disabled sx={{ opacity: '1 !important', flexDirection: 'column', alignItems: 'flex-start' }}>
          <Typography variant="subtitle2">{user.displayName}</Typography>
          <Typography variant="body2" color="textSecondary">
            @{user.userName}
          </Typography>
        </MenuItem>
        <Divider />
        {links.map((link) => (
          <MenuItem key={link.to} component={RouterLink} to={link.to} onClick={close}>
            {link.label}
          </MenuItem>
        ))}
        {staffLinks.length > 0 && <Divider />}
        {staffLinks.map((link) => (
          <MenuItem key={link.to} component={RouterLink} to={link.to} onClick={close}>
            {link.label}
          </MenuItem>
        ))}
        <Divider />
        <MenuItem onClick={handleLogout}>Вийти</MenuItem>
      </Menu>
    </>
  )
}
