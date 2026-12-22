import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Divider from '@mui/material/Divider'
import Drawer from '@mui/material/Drawer'
import List from '@mui/material/List'
import ListItemButton from '@mui/material/ListItemButton'
import ListItemText from '@mui/material/ListItemText'
import ListSubheader from '@mui/material/ListSubheader'
import Stack from '@mui/material/Stack'
import { NavLink } from 'react-router-dom'
import type { CurrentUser } from '../../features/auth/types'
import { HeaderSearch } from './HeaderSearch'
import { ASSISTANT_LINK, CREATE_LINKS, SECTION_LINKS } from './navigation'

interface MobileDrawerProps {
  open: boolean
  onClose: () => void
  user: CurrentUser | null
  isChef: boolean
}

/** Бургер-меню для мобільних: пошук, розділи, створення, вхід. */
export function MobileDrawer({ open, onClose, user, isChef }: MobileDrawerProps) {
  const navItem = (to: string, label: string) => (
    <ListItemButton key={to} component={NavLink} to={to} onClick={onClose}>
      <ListItemText primary={label} />
    </ListItemButton>
  )

  return (
    <Drawer anchor="left" open={open} onClose={onClose}>
      <Box sx={{ width: 300, p: 2 }} role="navigation" aria-label="Головне меню">
        <HeaderSearch onSubmitted={onClose} />
        <List>
          {user && navItem('/feed', 'Стрічка')}
          {navItem(ASSISTANT_LINK.to, ASSISTANT_LINK.label)}
          {SECTION_LINKS.map((link) => navItem(link.to, link.label))}
        </List>
        <Divider />
        {user ? (
          <List subheader={<ListSubheader disableSticky>Створити</ListSubheader>}>
            {CREATE_LINKS.filter((link) => !link.chefOnly || isChef).map((link) => navItem(link.to, link.label))}
          </List>
        ) : (
          <Stack spacing={1} sx={{ pt: 2 }}>
            <Button variant="contained" component={NavLink} to="/register" onClick={onClose}>
              Реєстрація
            </Button>
            <Button variant="outlined" component={NavLink} to="/login" onClick={onClose}>
              Увійти
            </Button>
          </Stack>
        )}
      </Box>
    </Drawer>
  )
}
