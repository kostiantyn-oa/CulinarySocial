import type { IngredientInput } from '../../api/types'

/** Помилки сервера «ingredient.name» → { name: … }. */
export function ingredientErrors(errors: Record<string, string[]> | undefined): Partial<Record<keyof IngredientInput, string>> {
  return Object.fromEntries(Object.entries(errors ?? {}).map(([key, messages]) => [key.replace(/^ingredient\./, ''), messages[0]]))
}
