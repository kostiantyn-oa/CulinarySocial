import { api } from './client'
import type {
  LikeStateDto,
  PagedResult,
  RecipeCardDto,
  RecipeCatalogParams,
  RecipeDetailDto,
  RecipeEditorDto,
  RecipeScaleDto,
  SaveRecipeRequest,
  SignatureStateDto,
} from './types'

/** Списки в query string — повторенням ключа (?diet=Vegan&diet=GlutenFree), як чекає ASP.NET Core. */
function toSearchParams(params: object): URLSearchParams {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === '' || value === false) continue
    if (Array.isArray(value)) value.forEach((v) => search.append(key, String(v)))
    else search.append(key, String(value))
  }
  return search
}

export const recipesApi = {
  /** «Фірмовий» — лише кухар, до 5 опублікованих рецептів */
  setSignature: (id: string, isSignature: boolean) => api.put<SignatureStateDto>(`/recipes/${id}/signature`, { isSignature }).then((r) => r.data),
  // ---- редактор ----
  create: (body: SaveRecipeRequest) => api.post<RecipeEditorDto>('/recipes', body).then((r) => r.data),
  update: (id: string, body: SaveRecipeRequest) => api.put<RecipeEditorDto>(`/recipes/${id}`, body).then((r) => r.data),
  getForEdit: (id: string) => api.get<RecipeEditorDto>(`/recipes/${id}/edit`).then((r) => r.data),
  publish: (id: string) => api.post<RecipeEditorDto>(`/recipes/${id}/publish`).then((r) => r.data),
  remove: (id: string) => api.delete(`/recipes/${id}`).then(() => undefined),

  // ---- читання ----
  getBySlug: (slug: string) => api.get<RecipeDetailDto>(`/recipes/${encodeURIComponent(slug)}`).then((r) => r.data),
  scale: (id: string, servings: number, signal?: AbortSignal) =>
    api.get<RecipeScaleDto>(`/recipes/${id}/scale`, { params: { servings }, signal }).then((r) => r.data),
  similar: (id: string, limit = 4) =>
    api.get<RecipeCardDto[]>(`/recipes/${id}/similar`, { params: { limit } }).then((r) => r.data),
  catalog: (params: RecipeCatalogParams, signal?: AbortSignal) =>
    api.get<PagedResult<RecipeCardDto>>('/recipes', { params: toSearchParams(params), signal }).then((r) => r.data),

  // ---- лайк ----
  /** Перегляд для статистики автора; «раз на день» — див. useRegisterView */
  registerView: (id: string) => api.post(`/recipes/${id}/view`).then(() => undefined),
  like: (id: string) => api.post<LikeStateDto>(`/recipes/${id}/like`).then((r) => r.data),
  unlike: (id: string) => api.delete<LikeStateDto>(`/recipes/${id}/like`).then((r) => r.data),
}
