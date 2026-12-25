import type { RecipeDetailDto, UnitRefDto } from '../../../api/types'

export type RecipeStep = RecipeDetailDto['steps'][number]

/** Рядок інгредієнта, уже перерахований на вибрані порції */
export interface CookingIngredient {
  id: string
  name: string
  amount: number | null
  unit: UnitRefDto | null
  note: string | null
  isOptional: boolean
}

export interface CookingIngredients {
  servings: number
  groups: { id: string; title: string | null; ingredients: CookingIngredient[] }[]
}
