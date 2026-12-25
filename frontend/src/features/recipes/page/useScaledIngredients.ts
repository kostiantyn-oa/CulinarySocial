import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { recipesApi } from '../../../api/recipes'
import type { RecipeDetailDto } from '../../../api/types'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'

/**
 * Інгредієнти на вибрані порції. Перерахунок робить бекенд (Domain: QuantityScaler) —
 * одне джерело правди для сторінки, режиму готування, сетів меню й списку покупок.
 */
export function useScaledIngredients(recipe: RecipeDetailDto, servings: number) {
  const debounced = useDebouncedValue(servings, 300)
  const isBase = servings === recipe.servings
  const { data, isFetching } = useQuery({
    queryKey: ['recipes', recipe.id, 'scale', debounced],
    queryFn: ({ signal }) => recipesApi.scale(recipe.id, debounced, signal),
    enabled: debounced !== recipe.servings,
    placeholderData: keepPreviousData,
    staleTime: Infinity,
  })
  const byId = new Map(isBase ? [] : data?.ingredients.map((i) => [i.id, i]))

  return {
    /** Кількості ще перераховуються — показано попередні */
    waiting: !isBase && (isFetching || debounced !== servings),
    groups: recipe.ingredientGroups.map((group) => ({
      ...group,
      ingredients: group.ingredients.map((item) => {
        const scaled = byId.get(item.id)
        return { ...item, amount: scaled?.amount ?? item.amount, unit: scaled?.unit ?? item.unit, exactAmount: scaled?.exactAmount ?? null }
      }),
    })),
  }
}
