import { api } from './client'
import type { BlogPostCardDto, BlogPostDto, BlogPostEditorDto, LikeStateDto, PagedResult, SavePostRequest, TagCountDto } from './types'

export const postsApi = {
  // ---- читання ----
  list: (params: { tag?: string; author?: string; page?: number; pageSize?: number }) =>
    api.get<PagedResult<BlogPostCardDto>>('/posts', { params }).then((r) => r.data),
  tags: () => api.get<TagCountDto[]>('/posts/tags').then((r) => r.data),
  getBySlug: (slug: string) => api.get<BlogPostDto>(`/posts/${encodeURIComponent(slug)}`).then((r) => r.data),

  // ---- редактор (кухарі) ----
  getForEdit: (id: string) => api.get<BlogPostEditorDto>(`/posts/${id}/edit`).then((r) => r.data),
  create: (body: SavePostRequest) => api.post<BlogPostEditorDto>('/posts', body).then((r) => r.data),
  update: (id: string, body: SavePostRequest) => api.put<BlogPostEditorDto>(`/posts/${id}`, body).then((r) => r.data),
  publish: (id: string) => api.post<BlogPostEditorDto>(`/posts/${id}/publish`).then((r) => r.data),
  remove: (id: string) => api.delete(`/posts/${id}`).then(() => undefined),

  // ---- лайк ----
  like: (id: string) => api.post<LikeStateDto>(`/posts/${id}/like`).then((r) => r.data),
  unlike: (id: string) => api.delete<LikeStateDto>(`/posts/${id}/like`).then((r) => r.data),
}
