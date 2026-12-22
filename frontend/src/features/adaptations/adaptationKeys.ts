/** Ключі кешу «Моїх версій». Скидання ['adaptations'] оновлює і списки, і сторінки. */
export const adaptationKeys = {
  all: ['adaptations'] as const,
  mine: (recipeId?: string) => ['adaptations', 'mine', recipeId ?? null] as const,
  detail: (id: string) => ['adaptations', 'detail', id] as const,
}
