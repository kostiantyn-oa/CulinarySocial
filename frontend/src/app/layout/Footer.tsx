import Box from '@mui/material/Box'
import Container from '@mui/material/Container'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import { ThemeSwitcher } from '../../theme/ThemeSwitcher'
import { APP_NAME } from '../config'
import { SECTION_LINKS } from './navigation'

const CURRENT_YEAR = new Date().getFullYear()

/** Футер: про проєкт, правила, розділи, перемикач теми. */
export function Footer() {
  const links = [{ to: '/about', label: 'Про проєкт' }, { to: '/rules', label: 'Правила спільноти' }, ...SECTION_LINKS]

  return (
    <Box component="footer" sx={{ borderTop: 1, borderColor: 'divider', mt: 'auto', py: 3 }}>
      <Container maxWidth="xl">
        <Stack
          direction={{ xs: 'column', md: 'row' }}
          spacing={2}
          sx={{ justifyContent: 'space-between', alignItems: { xs: 'flex-start', md: 'center' } }}
        >
          <Stack direction="row" useFlexGap spacing={2} sx={{ flexWrap: 'wrap' }}>
            {links.map((link) => (
              <Link key={link.to} component={RouterLink} to={link.to} underline="hover" color="text.secondary">
                {link.label}
              </Link>
            ))}
          </Stack>
          <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
            <ThemeSwitcher />
            <Typography variant="body2" color="text.secondary">
              © {CURRENT_YEAR} {APP_NAME}
            </Typography>
          </Stack>
        </Stack>
      </Container>
    </Box>
  )
}
