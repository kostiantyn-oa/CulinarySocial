import { useState } from 'react'
import Avatar from '@mui/material/Avatar'
import Divider from '@mui/material/Divider'
import IconButton from '@mui/material/IconButton'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import { Link as RouterLink } from 'react-router-dom'
import { hasRole } from '../../features/auth/useCurrentUser'
import type { CurrentUser } from '../../features/auth/types'

/** Меню аватара. Пункт «Вийти» запрацює на етапі 2. */
export function UserMenu({ user }: { user: CurrentUser }) {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const close = () => setAnchor(null)

  const links = [
    { to: `/u/${user.userName}`, label: 'Мій профіль' },
    { to: '/studio', label: 'Студія' },
    { to: '/collections', label: 'Мої колекції' },
    { to: '/my-versions', label: 'Мої версії рецептів' },
    { to: '/shopping-list', label: 'Список покупок' },
    { to: '/settings', label: 'Налаштування' },
  ]
  const staffLinks = [
    ...(hasRole(user, 'Moderator') ? [{ to: '/moderation', label: 'Панель модерації' }] : []),
    ...(hasRole(user, 'Admin') ? [{ to: '/admin', label: 'Адмін-панель' }] : []),
  ]

  return (
    <>
      <IconButton onClick={(e) => setAnchor(e.currentTarget)} aria-label="Меню користувача" sx={{ p: 0.5 }}>
        <Avatar src={user.avatarUrl} alt={user.displayName} sx={{ width: 32, height: 32 }}>
          {user.displayName.charAt(0).toUpperCase()}
        </Avatar>
      </IconButton>
      <Menu anchorEl={anchor} open={Boolean(anchor)} onClose={close}>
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
        <MenuItem onClick={close}>Вийти</MenuItem>
      </Menu>
    </>
  )
}
