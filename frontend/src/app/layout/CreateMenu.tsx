import { useState } from 'react'
import Add from '@mui/icons-material/Add'
import Button from '@mui/material/Button'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import { Link as RouterLink } from 'react-router-dom'
import { CREATE_LINKS } from './navigation'

/** «+ Створити»: рецепт — усім авторизованим, блог-пост і сет меню — лише кухарям. */
export function CreateMenu({ isChef }: { isChef: boolean }) {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const close = () => setAnchor(null)

  return (
    <>
      <Button
        variant="outlined"
        startIcon={<Add />}
        onClick={(e) => setAnchor(e.currentTarget)}
        aria-haspopup="menu"
        aria-expanded={anchor ? 'true' : undefined}
      >
        Створити
      </Button>
      <Menu anchorEl={anchor} open={Boolean(anchor)} onClose={close}>
        {CREATE_LINKS.filter((link) => !link.chefOnly || isChef).map((link) => (
          <MenuItem key={link.to} component={RouterLink} to={link.to} onClick={close}>
            {link.label}
          </MenuItem>
        ))}
      </Menu>
    </>
  )
}
