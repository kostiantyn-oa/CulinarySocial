import { api } from './client'
import type { CollectionSummaryDto, FollowListItemDto, PagedResult, PublicProfileDto, RecipeCardDto, UserReviewDto } from './types'

export const usersApi = {
  profile: (userName: string) => api.get<PublicProfileDto>(`/users/${encodeURIComponent(userName)}`).then((r) => r.data),
  recipes: (userName: string, page: number, pageSize: number) =>
    api.get<PagedResult<RecipeCardDto>>(`/users/${encodeURIComponent(userName)}/recipes`, { params: { page, pageSize } }).then((r) => r.data),
  reviews: (userName: string, page: number, pageSize: number) =>
    api.get<PagedResult<UserReviewDto>>(`/users/${encodeURIComponent(userName)}/reviews`, { params: { page, pageSize } }).then((r) => r.data),
  collections: (userName: string) =>
    api.get<CollectionSummaryDto[]>(`/users/${encodeURIComponent(userName)}/collections`).then((r) => r.data),
  followers: (userName: string, page: number) =>
    api.get<PagedResult<FollowListItemDto>>(`/users/${encodeURIComponent(userName)}/followers`, { params: { page } }).then((r) => r.data),
  following: (userName: string, page: number) =>
    api.get<PagedResult<FollowListItemDto>>(`/users/${encodeURIComponent(userName)}/following`, { params: { page } }).then((r) => r.data),
  follow: (userId: string) => api.post(`/users/${userId}/follow`).then(() => undefined),
  unfollow: (userId: string) => api.delete(`/users/${userId}/follow`).then(() => undefined),
}
