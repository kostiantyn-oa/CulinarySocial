import { api } from './client'
import type { ContentStatus, RecipeStatsDto, StatsDays, StudioMenusDto, StudioPostsDto, StudioRecipesDto, StudioStatsDto } from './types'

interface StudioParams {
  status?: ContentStatus
  page?: number
  pageSize?: number
}

export const studioApi = {
  recipes: (params: StudioParams) =>
    api.get<StudioRecipesDto>('/studio/recipes', { params }).then((r) => r.data),
  posts: (params: StudioParams) => api.get<StudioPostsDto>('/studio/posts', { params }).then((r) => r.data),
  menus: (params: StudioParams) => api.get<StudioMenusDto>('/studio/menus', { params }).then((r) => r.data),
  stats: (days: StatsDays) => api.get<StudioStatsDto>('/studio/stats', { params: { days } }).then((r) => r.data),
  recipeStats: (id: string, days: StatsDays) =>
    api.get<RecipeStatsDto>(`/studio/stats/recipes/${id}`, { params: { days } }).then((r) => r.data),
}
