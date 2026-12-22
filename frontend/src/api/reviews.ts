import { api } from './client'
import type { PagedResult, RecipeReviewsDto, ReviewDto, ReviewPhotoDto, ReviewRequest, ReviewsParams } from './types'

export const reviewsApi = {
  forRecipe: (recipeId: string, params: ReviewsParams) =>
    api
      .get<RecipeReviewsDto>(`/recipes/${recipeId}/reviews`, { params: { ...params, withPhotos: params.withPhotos || undefined } })
      .then((r) => r.data),
  photos: (recipeId: string, page = 1, pageSize = 24) =>
    api.get<PagedResult<ReviewPhotoDto>>(`/recipes/${recipeId}/reviews/photos`, { params: { page, pageSize } }).then((r) => r.data),
  create: (recipeId: string, body: ReviewRequest) => api.post<ReviewDto>(`/recipes/${recipeId}/reviews`, body).then((r) => r.data),
  update: (id: string, body: ReviewRequest) => api.put<ReviewDto>(`/reviews/${id}`, body).then((r) => r.data),
  remove: (id: string) => api.delete(`/reviews/${id}`).then(() => undefined),
  reply: (id: string, text: string) => api.put<ReviewDto>(`/reviews/${id}/reply`, { text }).then((r) => r.data),
  setAuthorsChoice: (id: string, isAuthorsChoice: boolean) =>
    api.put<ReviewDto>(`/reviews/${id}/authors-choice`, { isAuthorsChoice }).then((r) => r.data),
}
