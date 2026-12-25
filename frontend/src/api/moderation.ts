import { api } from './client'
import type {
  AppealDto,
  HiddenContentDto,
  IngredientInput,
  ModerationActionType,
  ModerationCountsDto,
  ModerationLogDto,
  ModerationTargetType,
  ModerationUserDto,
  ModerationVerificationDto,
  PagedResult,
  PendingIngredientDto,
  ReportGroupDto,
  ReportReason,
  ResolveReportsBody,
  SanctionInput,
  VerificationStatus,
} from './types'

/** Дії будь-якого користувача: поскаржитися, попросити про повторну перевірку свого запису. */
export const reportsApi = {
  create: (body: { targetType: ModerationTargetType; targetId: string; reason: ReportReason; comment: string | null }) =>
    api.post('/reports', body).then(() => undefined),
  hidden: (type: ModerationTargetType, id: string) => api.get<HiddenContentDto>(`/appeals/${type}/${id}`).then((r) => r.data),
  appeal: (type: ModerationTargetType, id: string, message: string | null) =>
    api.post<HiddenContentDto>(`/appeals/${type}/${id}`, { message }).then((r) => r.data),
}

const post = (url: string, body: unknown = {}) => api.post(`/moderation/${url}`, body).then(() => undefined)
const list = <T>(url: string, params: object) => api.get<PagedResult<T>>(`/moderation/${url}`, { params }).then((r) => r.data)

export const moderationApi = {
  counts: () => api.get<ModerationCountsDto>('/moderation/counts').then((r) => r.data),

  reports: (page: number) => list<ReportGroupDto>('reports', { page }),
  resolve: (type: ModerationTargetType, id: string, body: ResolveReportsBody) => post(`reports/${type}/${id}/resolve`, body),
  restore: (type: ModerationTargetType, id: string, reason: string | null) => post(`content/${type}/${id}/restore`, { reason }),

  appeals: (page: number) => list<AppealDto>('appeals', { page }),
  approveAppeal: (id: string) => post(`appeals/${id}/approve`),
  rejectAppeal: (id: string, reason: string) => post(`appeals/${id}/reject`, { reason }),

  verifications: (status: VerificationStatus, page: number) => list<ModerationVerificationDto>('verifications', { status, page }),
  approveVerification: (id: string, comment: string | null) => post(`verifications/${id}/approve`, { comment }),
  rejectVerification: (id: string, comment: string) => post(`verifications/${id}/reject`, { comment }),

  ingredients: (page: number) => list<PendingIngredientDto>('ingredients', { page }),
  approveIngredient: (id: string, body: IngredientInput) => post(`ingredients/${id}/approve`, body),
  rejectIngredient: (id: string, reason: string) => post(`ingredients/${id}/reject`, { reason }),
  mergeIngredient: (id: string, targetId: string) => post(`ingredients/${id}/merge`, { targetId }),

  user: (id: string) => api.get<ModerationUserDto>(`/moderation/users/${id}`).then((r) => r.data),
  sanction: (id: string, sanction: SanctionInput, reason: string) =>
    api.post<ModerationUserDto>(`/moderation/users/${id}/sanctions`, { sanction, reason }).then((r) => r.data),
  unblock: (id: string, reason: string | null) => api.post<ModerationUserDto>(`/moderation/users/${id}/unblock`, { reason }).then((r) => r.data),

  log: (type: ModerationActionType | null, page: number) => list<ModerationLogDto>('log', { type: type ?? undefined, page }),
}
