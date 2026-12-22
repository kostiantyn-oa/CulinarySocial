import Alert from '@mui/material/Alert'
import Link from '@mui/material/Link'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { meApi } from '../../../api/me'
import type { RecipeDetailDto } from '../../../api/types'
import { useAuth } from '../../auth/useAuth'
import { useDictionary } from '../../dictionaries/useDictionaries'

/**
 * Банер «Містить ваш алерген» (специфікація, сторінка рецепта, п. 4). Порівняння — у браузері:
 * харчовий профіль приватний і вже є в кеші, а алергени рецепта приходять разом із ним.
 */
export function DietProfileBanner({ recipe }: { recipe: RecipeDetailDto }) {
  const { user } = useAuth()
  const { data: profile } = useQuery({
    queryKey: ['me', 'diet-profile'],
    queryFn: meApi.dietProfile,
    enabled: Boolean(user),
    staleTime: 5 * 60_000,
  })
  const { data: allergens = [] } = useDictionary('allergens')

  if (!profile) return null

  const mine = allergens.filter((a) => profile.allergenIds.includes(a.id) && recipe.allergenSlugs.includes(a.slug))
  const ingredientIds = new Set(recipe.ingredientGroups.flatMap((g) => g.ingredients.map((i) => i.ingredientId)))
  const disliked = profile.dislikedIngredients.filter((i) => ingredientIds.has(i.id))

  if (mine.length === 0 && disliked.length === 0) return null

  return (
    <Alert severity={mine.length > 0 ? 'warning' : 'info'} sx={{ displayPrint: 'none' }}>
      {mine.length > 0 && (
        <>
          <strong>Містить ваш алерген: {mine.map((a) => a.name.toLowerCase()).join(', ')}.</strong>{' '}
        </>
      )}
      {disliked.length > 0 && <>Є інгредієнти, які ви не любите: {disliked.map((i) => i.name.toLowerCase()).join(', ')}. </>}
      <Link component={RouterLink} to="/settings?tab=diet" color="inherit">
        Харчовий профіль
      </Link>
    </Alert>
  )
}
