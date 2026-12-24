import { api } from './client'
import type {
  LikeStateDto,
  MenuScaleDto,
  MenuSetCardDto,
  MenuSetDto,
  MenuSetEditorDto,
  PagedResult,
  SaveMenuRequest,
  SaveStateDto,
  TagCountDto,
} from './types'

export const menusApi = {
  // ---- читання ----
  list: (params: { tag?: string; author?: string; recipeId?: string; page?: number; pageSize?: number }) =>
    api.get<PagedResult<MenuSetCardDto>>('/menus', { params }).then((r) => r.data),
  tags: () => api.get<TagCountDto[]>('/menus/tags').then((r) => r.data),
  getBySlug: (slug: string) => api.get<MenuSetDto>(`/menus/${encodeURIComponent(slug)}`).then((r) => r.data),
  scale: (id: string, guests: number, signal?: AbortSignal) =>
    api.get<MenuScaleDto>(`/menus/${id}/scale`, { params: { guests }, signal }).then((r) => r.data),

  // ---- конструктор (кухарі) ----
  getForEdit: (id: string) => api.get<MenuSetEditorDto>(`/menus/${id}/edit`).then((r) => r.data),
  create: (body: SaveMenuRequest) => api.post<MenuSetEditorDto>('/menus', body).then((r) => r.data),
  update: (id: string, body: SaveMenuRequest) => api.put<MenuSetEditorDto>(`/menus/${id}`, body).then((r) => r.data),
  publish: (id: string) => api.post<MenuSetEditorDto>(`/menus/${id}/publish`).then((r) => r.data),
  remove: (id: string) => api.delete(`/menus/${id}`).then(() => undefined),

  // ---- лайк і збереження ----
  like: (id: string) => api.post<LikeStateDto>(`/menus/${id}/like`).then((r) => r.data),
  unlike: (id: string) => api.delete<LikeStateDto>(`/menus/${id}/like`).then((r) => r.data),
  save: (id: string) => api.post<SaveStateDto>(`/menus/${id}/save`).then((r) => r.data),
  unsave: (id: string) => api.delete<SaveStateDto>(`/menus/${id}/save`).then((r) => r.data),
  saved: (params: { page?: number; pageSize?: number }) =>
    api.get<PagedResult<MenuSetCardDto>>('/me/saved-menus', { params }).then((r) => r.data),
}
