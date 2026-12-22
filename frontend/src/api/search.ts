import { api } from './client'
import type { LeftoversResultDto } from './types'

export const searchApi = {
  leftovers: (ingredientIds: string[], hasBasics: boolean, signal?: AbortSignal) =>
    api.post<LeftoversResultDto>('/search/leftovers', { ingredientIds, hasBasics }, { signal }).then((r) => r.data),
}
