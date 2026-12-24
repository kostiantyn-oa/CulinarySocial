import type { ReactNode } from 'react'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import RestaurantMenuOutlined from '@mui/icons-material/RestaurantMenuOutlined'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardActions from '@mui/material/CardActions'
import CardContent from '@mui/material/CardContent'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { MenuSetCardDto } from '../../api/types'
import { days, dishes, formatCookingTime } from './menuLabels'

interface MenuCardProps {
  menu: MenuSetCardDto
  href?: string
  /** Мітка над назвою (статус у Студії) */
  badge?: ReactNode
  actions?: ReactNode
  showAuthor?: boolean
}

/** Картка сету меню: каталог, профіль, Студія, збережені, головна, стрічка. */
export function MenuCard({ menu, href, badge, actions, showAuthor = true }: MenuCardProps) {
  const facts = [menu.layout === 'Days' && menu.sectionsCount > 0 && days(menu.sectionsCount), dishes(menu.recipesCount), formatCookingTime(menu.time)]
  return (
    <Card sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <CardActionArea component={RouterLink} to={href ?? `/menus/${menu.slug}`} sx={{ flexGrow: 1, display: 'flex', flexDirection: 'column', alignItems: 'stretch', justifyContent: 'flex-start' }}>
        {menu.cover ? (
          <Box component="img" src={menu.cover.url} alt="" loading="lazy" sx={{ display: 'block', width: '100%', aspectRatio: '16 / 9', objectFit: 'cover', bgcolor: 'action.hover' }} />
        ) : (
          <Box sx={{ aspectRatio: '16 / 9', display: 'grid', placeItems: 'center', bgcolor: 'action.hover', color: 'text.disabled' }}>
            <RestaurantMenuOutlined fontSize="large" />
          </Box>
        )}
        <CardContent sx={{ flexGrow: 1 }}>
          <Stack spacing={1}>
            {badge && <Box>{badge}</Box>}
            <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600, lineHeight: 1.3, overflowWrap: 'anywhere' }}>
              {menu.title}
            </Typography>
            <Typography variant="body2" color="textSecondary">
              {facts.filter(Boolean).join(' · ')}
            </Typography>
            {menu.tags.length > 0 && (
              <Typography variant="body2" color="textSecondary">
                {menu.tags.map((t) => `#${t.name}`).join(' ')}
              </Typography>
            )}
            {(showAuthor || menu.likesCount > 0) && (
              <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                {showAuthor && (
                  <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                    <Typography variant="body2">{menu.author.displayName}</Typography>
                    {menu.author.isVerified && <VerifiedOutlined sx={{ fontSize: 16 }} color="primary" aria-label="Верифікований кухар" />}
                  </Stack>
                )}
                {menu.likesCount > 0 && (
                  <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', color: 'text.secondary' }}>
                    <FavoriteBorderOutlined sx={{ fontSize: 16 }} />
                    <Typography variant="body2">{menu.likesCount}</Typography>
                  </Stack>
                )}
              </Stack>
            )}
          </Stack>
        </CardContent>
      </CardActionArea>
      {actions && <CardActions sx={{ pt: 0 }}>{actions}</CardActions>}
    </Card>
  )
}
