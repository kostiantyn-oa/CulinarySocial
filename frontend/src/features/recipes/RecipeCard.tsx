import type { ReactNode } from 'react'
import AccessTimeOutlined from '@mui/icons-material/AccessTimeOutlined'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import StarOutlined from '@mui/icons-material/StarOutlined'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardActions from '@mui/material/CardActions'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { RecipeCardDto } from '../../api/types'
import { DIFFICULTY_LABELS, dietLabels, formatMinutes } from './labels'

interface RecipeCardProps {
  recipe: RecipeCardDto
  /** Куди веде клік по картці (за замовчуванням — сторінка рецепта) */
  href?: string
  /** Мітка над назвою (статус у Студії) */
  badge?: ReactNode
  /** Кнопки внизу картки */
  actions?: ReactNode
  /** Показувати автора (у Студії не потрібно) */
  showAuthor?: boolean
}

/** Картка рецепта: каталог, «Схожі», Студія, профіль, стрічка, головна; згодом колекції. */
export function RecipeCard({ recipe, href, badge, actions, showAuthor = true }: RecipeCardProps) {
  const diets = dietLabels(recipe)

  return (
    <Card sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <CardActionArea component={RouterLink} to={href ?? `/recipes/${recipe.slug}`} sx={{ flexGrow: 1, display: 'flex', flexDirection: 'column', alignItems: 'stretch' }}>
        {recipe.cover ? (
          <Box
            component="img"
            src={recipe.cover.url}
            alt=""
            loading="lazy"
            sx={{ display: 'block', width: '100%', aspectRatio: '4 / 3', objectFit: 'cover', bgcolor: 'action.hover' }}
          />
        ) : (
          <Box sx={{ aspectRatio: '4 / 3', display: 'grid', placeItems: 'center', bgcolor: 'action.hover', color: 'text.disabled' }}>
            <RestaurantOutlined fontSize="large" />
          </Box>
        )}

        <CardContent sx={{ flexGrow: 1 }}>
          <Stack spacing={1}>
            {(badge || recipe.isSignature) && (
              <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {badge}
                {recipe.isSignature && <Chip size="small" color="primary" label="Фірмовий" />}
              </Stack>
            )}

            <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600, lineHeight: 1.3 }}>
              {recipe.title}
            </Typography>

            {showAuthor && (
              <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', color: 'text.secondary' }}>
                <Typography variant="body2">{recipe.author.displayName}</Typography>
                {recipe.author.isVerified && <VerifiedOutlined sx={{ fontSize: 16 }} color="primary" aria-label="Верифікований кухар" />}
              </Stack>
            )}

            <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', color: 'text.secondary', flexWrap: 'wrap' }}>
              {recipe.totalMinutes !== null && (
                <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                  <AccessTimeOutlined sx={{ fontSize: 16 }} />
                  <Typography variant="body2">{formatMinutes(recipe.totalMinutes)}</Typography>
                </Stack>
              )}
              <Typography variant="body2">{DIFFICULTY_LABELS[recipe.difficulty]}</Typography>
              {recipe.ratingCount > 0 && (
                <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                  <StarOutlined sx={{ fontSize: 16 }} />
                  <Typography variant="body2">
                    {recipe.ratingAverage.toFixed(1)} ({recipe.ratingCount})
                  </Typography>
                </Stack>
              )}
              {recipe.likesCount > 0 && (
                <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                  <FavoriteBorderOutlined sx={{ fontSize: 16 }} />
                  <Typography variant="body2">{recipe.likesCount}</Typography>
                </Stack>
              )}
            </Stack>

            {diets.length > 0 && (
              <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {diets.map((d) => (
                  <Chip key={d} size="small" variant="outlined" color="success" label={d} />
                ))}
              </Stack>
            )}
          </Stack>
        </CardContent>
      </CardActionArea>

      {actions && <CardActions sx={{ pt: 0 }}>{actions}</CardActions>}
    </Card>
  )
}
