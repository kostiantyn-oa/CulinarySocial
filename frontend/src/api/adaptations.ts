import { api } from './client'
import type { AdaptationDetailDto, AdaptationRequest, AdaptationSummaryDto } from './types'

/** «Мої версії» рецептів — приватні, лише для власника. */
export const adaptationsApi = {
  mine: (recipeId?: string) => api.get<AdaptationSummaryDto[]>('/me/adaptations', { params: { recipeId } }).then((r) => r.data),
  get: (id: string) => api.get<AdaptationDetailDto>(`/adaptations/${id}`).then((r) => r.data),
  create: (recipeId: string, body: AdaptationRequest) => api.post<AdaptationDetailDto>('/adaptations', { recipeId, ...body }).then((r) => r.data),
  update: (id: string, body: AdaptationRequest) => api.put<AdaptationDetailDto>(`/adaptations/${id}`, body).then((r) => r.data),
  remove: (id: string) => api.delete(`/adaptations/${id}`).then(() => undefined),
}
