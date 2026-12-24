import { api } from './client'
import type { LeftoversResultDto, SuggestResultDto } from './types'

export const searchApi = {
  suggest: (q: string, signal?: AbortSignal) => api.get<SuggestResultDto>('/search/suggest', { params: { q }, signal }).then((r) => r.data),
  leftovers: (ingredientIds: string[], hasBasics: boolean, signal?: AbortSignal) =>
    api.post<LeftoversResultDto>('/search/leftovers', { ingredientIds, hasBasics }, { signal }).then((r) => r.data),
}
