import { api } from './client'
import type { CollectionDetailDto, CollectionRequest, CollectionSummaryDto, SaveStateDto } from './types'

export const collectionsApi = {
  /** recipeId — позначити, в яких колекціях уже є цей рецепт */
  mine: (recipeId?: string) => api.get<CollectionSummaryDto[]>('/me/collections', { params: { recipeId } }).then((r) => r.data),
  get: (id: string, page: number, pageSize: number) =>
    api.get<CollectionDetailDto>(`/collections/${id}`, { params: { page, pageSize } }).then((r) => r.data),
  create: (body: CollectionRequest) => api.post<CollectionSummaryDto>('/collections', body).then((r) => r.data),
  update: (id: string, body: CollectionRequest) => api.put<CollectionSummaryDto>(`/collections/${id}`, body).then((r) => r.data),
  remove: (id: string) => api.delete(`/collections/${id}`).then(() => undefined),
  addRecipe: (id: string, recipeId: string) => api.post<SaveStateDto>(`/collections/${id}/recipes/${recipeId}`).then((r) => r.data),
  removeRecipe: (id: string, recipeId: string) => api.delete<SaveStateDto>(`/collections/${id}/recipes/${recipeId}`).then((r) => r.data),
}
