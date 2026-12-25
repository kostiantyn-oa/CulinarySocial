import { api } from './client'
import type { NotificationDto, NotificationSettingsDto, PagedResult } from './types'

export const notificationsApi = {
  list: (params: { unreadOnly: boolean; page: number; pageSize: number }) =>
    api.get<PagedResult<NotificationDto>>('/me/notifications', { params }).then((r) => r.data),
  unreadCount: () => api.get<{ count: number }>('/me/notifications/unread-count').then((r) => r.data.count),
  markRead: (id: string) => api.post(`/me/notifications/${id}/read`).then(() => undefined),
  markAllRead: () => api.post('/me/notifications/read-all').then(() => undefined),
  settings: () => api.get<NotificationSettingsDto>('/me/settings/notifications').then((r) => r.data),
  updateSettings: (body: NotificationSettingsDto) =>
    api.put<NotificationSettingsDto>('/me/settings/notifications', body).then((r) => r.data),
}
