import { api } from './client'
import type { CommentDto, CommentTarget, CommentsPageDto, LikeStateDto } from './types'

export const commentsApi = {
  list: (target: CommentTarget, page: number, pageSize: number) =>
    api.get<CommentsPageDto>('/comments', { params: { ...target, page, pageSize } }).then((r) => r.data),
  create: (target: CommentTarget, text: string, parentId?: string) =>
    api.post<CommentDto>('/comments', { ...target, parentId, text }).then((r) => r.data),
  update: (id: string, text: string) => api.put<CommentDto>(`/comments/${id}`, { text }).then((r) => r.data),
  remove: (id: string) => api.delete(`/comments/${id}`).then(() => undefined),
  like: (id: string) => api.post<LikeStateDto>(`/comments/${id}/like`).then((r) => r.data),
  unlike: (id: string) => api.delete<LikeStateDto>(`/comments/${id}/like`).then((r) => r.data),
}
