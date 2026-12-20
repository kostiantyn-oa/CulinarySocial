import type { Difficulty, RecipeStatus } from '../../api/types'

export const DIFFICULTY_LABELS: Record<Difficulty, string> = {
  Easy: 'Легко',
  Medium: 'Середньо',
  Hard: 'Складно',
}

export const STATUS_LABELS: Record<RecipeStatus, string> = {
  Draft: 'Чернетка',
  Published: 'Опубліковано',
  Hidden: 'Приховано модератором',
}

/** 95 → «1 год 35 хв» */
export function formatMinutes(minutes: number): string {
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  if (hours === 0) return `${rest} хв`
  return rest === 0 ? `${hours} год` : `${hours} год ${rest} хв`
}

/** Мітки дієт картки/сторінки: веганське «поглинає» вегетаріанське. */
export function dietLabels(r: { isVegan: boolean; isVegetarian: boolean; isGlutenFree: boolean; isLactoseFree: boolean }): string[] {
  return [
    r.isVegan && 'Веганське',
    r.isVegetarian && !r.isVegan && 'Вегетаріанське',
    r.isGlutenFree && 'Без глютену',
    r.isLactoseFree && 'Без лактози',
  ].filter((x): x is string => Boolean(x))
}
