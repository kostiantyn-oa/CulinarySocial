import { api } from './client'
import type { FeedItemDto, HomeDto, PagedResult, RecipeCardDto } from './types'

export const feedApi = {
  home: () => api.get<HomeDto>('/home').then((r) => r.data),
  following: (page: number, pageSize: number) =>
    api.get<PagedResult<FeedItemDto>>('/feed/following', { params: { page, pageSize } }).then((r) => r.data),
  popular: (page: number, pageSize: number) =>
    api.get<PagedResult<RecipeCardDto>>('/feed/popular', { params: { page, pageSize } }).then((r) => r.data),
}
