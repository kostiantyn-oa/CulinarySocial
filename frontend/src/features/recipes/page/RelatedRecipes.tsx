import Box from '@mui/material/Box'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { RecipeCardDto } from '../../../api/types'
import { RecipeCard } from '../RecipeCard'

interface RelatedRecipesProps {
  title: string
  recipes: RecipeCardDto[]
  showAuthor?: boolean
  /** Посилання «більше» праворуч від заголовка (блоки головної) */
  more?: { to: string; label: string }
}

/** Ряд карток із заголовком: блоки головної, «Більше від автора», «Схожі». Порожній — не показується. */
export function RelatedRecipes({ title, recipes, showAuthor = true, more }: RelatedRecipesProps) {
  if (recipes.length === 0) return null
  return (
    <Box component="section" sx={{ displayPrint: 'none' }}>
      <Stack direction="row" useFlexGap sx={{ alignItems: 'baseline', justifyContent: 'space-between', flexWrap: 'wrap', columnGap: 2, mb: 1.5 }}>
        <Typography variant="h5" component="h2">
          {title}
        </Typography>
        {more && (
          <Link component={RouterLink} to={more.to} underline="hover">
            {more.label}
          </Link>
        )}
      </Stack>
      <Grid container spacing={2}>
        {recipes.map((recipe) => (
          <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 3 }}>
            <RecipeCard recipe={recipe} showAuthor={showAuthor} />
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}
