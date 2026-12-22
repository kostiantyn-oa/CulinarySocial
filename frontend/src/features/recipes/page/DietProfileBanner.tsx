import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { meApi } from '../../../api/me'
import type { Diet, RecipeDetailDto } from '../../../api/types'
import { useAuth } from '../../auth/useAuth'
import { useDictionary } from '../../dictionaries/useDictionaries'

const DIET_CHECKS: Record<Diet, { label: string; fits: (r: RecipeDetailDto) => boolean }> = {
  Vegan: { label: 'веганська', fits: (r) => r.isVegan },
  Vegetarian: { label: 'вегетаріанська', fits: (r) => r.isVegetarian },
  GlutenFree: { label: 'без глютену', fits: (r) => r.isGlutenFree },
  LactoseFree: { label: 'без лактози', fits: (r) => r.isLactoseFree },
}

interface DietProfileBannerProps {
  recipe: RecipeDetailDto
  /** «Адаптувати?» — відкриває Culinary Assistant із харчовим профілем */
  onAdapt?: () => void
}

/**
 * Банер «Містить ваш алерген» (специфікація, сторінка рецепта, п. 4). Порівняння — у браузері:
 * харчовий профіль приватний і вже є в кеші, а алергени рецепта приходять разом із ним.
 */
export function DietProfileBanner({ recipe, onAdapt }: DietProfileBannerProps) {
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
  const brokenDiets = profile.diets.map((d) => DIET_CHECKS[d]).filter((c) => !c.fits(recipe))
  const ingredientIds = new Set(recipe.ingredientGroups.flatMap((g) => g.ingredients.map((i) => i.ingredientId)))
  const disliked = profile.dislikedIngredients.filter((i) => ingredientIds.has(i.id))

  const conflicts = mine.length > 0 || brokenDiets.length > 0
  if (!conflicts && disliked.length === 0) return null

  return (
    <Alert
      severity={conflicts ? 'warning' : 'info'}
      sx={{ displayPrint: 'none', flexWrap: { xs: 'wrap', sm: 'nowrap' }, '& .MuiAlert-message': { flex: '1 1 0' } }}
      action={
        conflicts && onAdapt ? (
          <Button color="inherit" size="small" variant="outlined" onClick={onAdapt}>
            Адаптувати?
          </Button>
        ) : undefined
      }
    >
      {mine.length > 0 && (
        <>
          <strong>Містить ваш алерген: {mine.map((a) => a.name.toLowerCase()).join(', ')}.</strong>{' '}
        </>
      )}
      {brokenDiets.length > 0 && <>Не відповідає вашій дієті: {brokenDiets.map((d) => d.label).join(', ')}. </>}
      {disliked.length > 0 && <>Є інгредієнти, які ви не любите: {disliked.map((i) => i.name.toLowerCase()).join(', ')}. </>}
      <Link component={RouterLink} to="/settings?tab=diet" color="inherit">
        Харчовий профіль
      </Link>
    </Alert>
  )
}
