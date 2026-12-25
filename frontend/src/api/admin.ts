import { api } from './client'
import type {
  AdminDashboardDto,
  AdminDictionaryItemDto,
  AdminDictionaryType,
  AdminIngredientDto,
  AdminUserDto,
  AdminUserFilter,
  AiSettingsDto,
  AiSettingsInput,
  AiStatsDto,
  DictionaryItemInput,
  IngredientInput,
  PagedResult,
  Role,
  StatsDays,
} from './types'

const get = <T>(url: string, params?: object) => api.get<T>(`/admin/${url}`, { params }).then((r) => r.data)

/** id = null — створити запис, інакше — змінити */
const save = (url: string, id: string | null, body: unknown) =>
  (id ? api.put(`/admin/${url}/${id}`, body) : api.post(`/admin/${url}`, body)).then(() => undefined)
const remove = (url: string, id: string) => api.delete(`/admin/${url}/${id}`).then(() => undefined)

export const adminApi = {
  dashboard: () => get<AdminDashboardDto>('dashboard'),

  users: (params: { q: string; filter: AdminUserFilter; page: number }) => get<PagedResult<AdminUserDto>>('users', { ...params, q: params.q || undefined }),
  setRoles: (id: string, roles: Role[]) => api.put<AdminUserDto>(`/admin/users/${id}/roles`, { roles }).then((r) => r.data),

  dictionary: (type: AdminDictionaryType) => get<AdminDictionaryItemDto[]>(`dictionaries/${type}`),
  saveItem: (type: AdminDictionaryType, id: string | null, body: DictionaryItemInput) => save(`dictionaries/${type}`, id, body),
  deleteItem: (type: AdminDictionaryType, id: string) => remove(`dictionaries/${type}`, id),

  ingredients: (params: { q: string; categoryId: string; page: number }) =>
    get<PagedResult<AdminIngredientDto>>('dictionaries/ingredients', { q: params.q || undefined, categoryId: params.categoryId || undefined, page: params.page }),
  saveIngredient: (id: string | null, body: IngredientInput) => save('dictionaries/ingredients', id, body),
  deleteIngredient: (id: string) => remove('dictionaries/ingredients', id),

  aiSettings: () => get<AiSettingsDto>('ai-settings'),
  saveAiSettings: (body: AiSettingsInput) => api.put<AiSettingsDto>('/admin/ai-settings', body).then((r) => r.data),
  aiStats: (days: StatsDays) => get<AiStatsDto>('ai-stats', { days }),
}
