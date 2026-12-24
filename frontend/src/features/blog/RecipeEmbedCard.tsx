import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { RecipeCardDto } from '../../api/types'
import { DIFFICULTY_LABELS, formatMinutes } from '../recipes/labels'

interface RecipeEmbedCardProps {
  recipe: RecipeCardDto | null
  /** Напис «Рецепт» над назвою — у пості; у сеті меню й так зрозуміло */
  showLabel?: boolean
}

/** Горизонтальна картка рецепта: у тексті поста й у сеті меню. null — рецепт видалено або приховано. */
export function RecipeEmbedCard({ recipe, showLabel = true }: RecipeEmbedCardProps) {
  if (!recipe) {
    return (
      <Card variant="outlined" sx={{ p: 2 }}>
        <Typography color="textSecondary">Цей рецепт більше недоступний.</Typography>
      </Card>
    )
  }

  const facts = [recipe.totalMinutes !== null && formatMinutes(recipe.totalMinutes), DIFFICULTY_LABELS[recipe.difficulty], recipe.author.displayName].filter(Boolean)
  return (
    <Card variant="outlined">
      <CardActionArea component={RouterLink} to={`/recipes/${recipe.slug}`} sx={{ display: 'flex', alignItems: 'stretch', justifyContent: 'flex-start' }}>
        <Box sx={{ flex: '0 0 auto', width: { xs: 112, sm: 176 }, minHeight: 112, bgcolor: 'action.hover', display: 'grid', placeItems: 'center', color: 'text.disabled', position: 'relative' }}>
          {recipe.cover ? (
            <Box component="img" src={recipe.cover.url} alt="" loading="lazy" sx={{ position: 'absolute', inset: 0, width: '100%', height: '100%', objectFit: 'cover' }} />
          ) : (
            <RestaurantOutlined />
          )}
        </Box>
        <Stack spacing={0.5} sx={{ p: 2, minWidth: 0, justifyContent: 'center' }}>
          {showLabel && (
            <Typography variant="overline" color="primary" sx={{ lineHeight: 1.4 }}>
              Рецепт
            </Typography>
          )}
          <Typography variant="subtitle1" component="p" sx={{ fontWeight: 600, lineHeight: 1.3 }}>
            {recipe.title}
          </Typography>
          <Typography variant="body2" color="textSecondary">
            {facts.join(' · ')}
          </Typography>
        </Stack>
      </CardActionArea>
    </Card>
  )
}
