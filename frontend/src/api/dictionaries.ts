import { api } from './client'
import type { DictionaryItem, DictionaryType, IngredientDto, SuggestIngredientResult, UnitDto } from './types'

export const dictionariesApi = {
  searchIngredients: (q: string, limit = 10, signal?: AbortSignal) =>
    api.get<IngredientDto[]>('/dictionaries/ingredients', { params: { q, limit }, signal }).then((r) => r.data),
  /** Конкретні інгредієнти за id (назви фільтрів каталогу з URL) */
  ingredientsByIds: (ids: string[]) =>
    api
      .get<IngredientDto[]>('/dictionaries/ingredients', {
        params: new URLSearchParams(ids.map((id) => ['ids', id])),
      })
      .then((r) => r.data),
  suggestIngredient: (name: string) =>
    api.post<SuggestIngredientResult>('/dictionaries/ingredients/suggest', { name }).then((r) => r.data),
  get: (type: DictionaryType) => api.get<DictionaryItem[]>(`/dictionaries/${type}`).then((r) => r.data),
  units: () => api.get<UnitDto[]>('/dictionaries/units').then((r) => r.data),
}
