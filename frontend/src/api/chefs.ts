import { api } from './client'
import type {
  ChefCardDto,
  ChefSpecialization,
  EligibilityDto,
  PagedResult,
  VerificationBody,
  VerificationRequestDto,
} from './types'

export const chefsApi = {
  list: (params: { q?: string; specialization?: ChefSpecialization; page: number; pageSize: number }, signal?: AbortSignal) =>
    api.get<PagedResult<ChefCardDto>>('/chefs', { params, signal }).then((r) => r.data),
}

export const verificationApi = {
  eligibility: () => api.get<EligibilityDto>('/verification/eligibility').then((r) => r.data),
  /** null — ще не подавав (бекенд відповідає 204) */
  mine: () => api.get<VerificationRequestDto | ''>('/verification').then((r) => r.data || null),
  submit: (body: VerificationBody) => api.post<VerificationRequestDto>('/verification', body).then((r) => r.data),
}
