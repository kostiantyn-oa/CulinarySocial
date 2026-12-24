import { api } from './client'
import type { ShoppingListDto } from './types'

const base = '/me/shopping-list'

export const shoppingListApi = {
  get: () => api.get<ShoppingListDto>(base).then((r) => r.data),
  addRecipe: (body: { recipeId: string; servings: number; excludedItemIds: string[] }) =>
    api.post<{ addedCount: number }>(`${base}/from-recipe`, body).then((r) => r.data),
  /** Кожна страва сету — по порції на гостя */
  addMenu: (body: { menuSetId: string; guests: number }) =>
    api.post<{ addedCount: number; recipesCount: number }>(`${base}/from-menu`, body).then((r) => r.data),
  addItem: (text: string) => api.post(`${base}/items`, { text }).then(() => undefined),
  check: (id: string, isChecked: boolean) => api.patch(`${base}/items/${id}`, { isChecked }).then(() => undefined),
  remove: (id: string) => api.delete(`${base}/items/${id}`).then(() => undefined),
  clearChecked: () => api.delete(`${base}/checked`).then(() => undefined),
}
