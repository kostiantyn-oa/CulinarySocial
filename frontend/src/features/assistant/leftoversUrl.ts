export const MAX_LEFTOVERS = 30

/** Продукти живуть в URL: результат можна надіслати, а «Назад» з рецепта повертає той самий список. */
export function leftoversParams(ids: string[], hasBasics = true): URLSearchParams {
  const params = new URLSearchParams({ tab: 'leftovers' })
  ids.forEach((id) => params.append('have', id))
  if (!hasBasics) params.set('basics', 'no')
  return params
}

const LEFTOVERS_KEYS = ['have', 'basics']

/** Переносить у нову адресу те, що належить іншій вкладці, — її пошук не губиться. */
export function keepOtherTab(next: URLSearchParams, current: URLSearchParams, own: 'leftovers' | 'description') {
  for (const [key, value] of current) {
    if (key !== 'tab' && LEFTOVERS_KEYS.includes(key) === (own === 'description')) next.append(key, value)
  }
  return next
}

export const leftoversUrl = (ids: string[]) => `/assistant?${leftoversParams(ids)}`
