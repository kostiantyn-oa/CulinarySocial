import { api } from './client'
import type { RecipeStatus, StudioRecipesDto } from './types'

export const studioApi = {
  recipes: (params: { status?: RecipeStatus; page?: number; pageSize?: number }) =>
    api.get<StudioRecipesDto>('/studio/recipes', { params }).then((r) => r.data),
}
