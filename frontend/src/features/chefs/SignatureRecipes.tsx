import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { recipesApi } from '../../api/recipes'
import { RecipeCard } from '../recipes/RecipeCard'

/** Фірмові рецепти — закріплені вгорі профілю кухаря. Немає жодного — блок не показуємо. */
export function SignatureRecipes({ userName }: { userName: string }) {
  const params = { author: userName, signatureOnly: true, pageSize: 5 }
  const { data } = useQuery({ queryKey: ['recipes', 'catalog', params], queryFn: () => recipesApi.catalog(params) })
  if (!data || data.items.length === 0) return null

  return (
    <Box component="section">
      <Typography variant="h5" component="h2" sx={{ mb: 1.5 }}>
        Фірмові рецепти
      </Typography>
      {/* один ряд із горизонтальним прокручуванням: на телефоні п'ять карток не відсувають вкладки вниз */}
      <Box sx={{ display: 'flex', gap: 2, overflowX: 'auto', pb: 1 }}>
        {data.items.map((recipe) => (
          <Box key={recipe.id} sx={{ flex: '0 0 auto', width: 232 }}>
            <RecipeCard recipe={recipe} showAuthor={false} />
          </Box>
        ))}
      </Box>
    </Box>
  )
}
