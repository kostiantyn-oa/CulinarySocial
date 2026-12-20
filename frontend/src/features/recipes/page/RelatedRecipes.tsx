import Box from '@mui/material/Box'
import Grid from '@mui/material/Grid'
import Typography from '@mui/material/Typography'
import type { RecipeCardDto } from '../../../api/types'
import { RecipeCard } from '../RecipeCard'

export function RelatedRecipes({ title, recipes, showAuthor = true }: { title: string; recipes: RecipeCardDto[]; showAuthor?: boolean }) {
  if (recipes.length === 0) return null
  return (
    <Box component="section" sx={{ displayPrint: 'none' }}>
      <Typography variant="h5" component="h2" gutterBottom>
        {title}
      </Typography>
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
