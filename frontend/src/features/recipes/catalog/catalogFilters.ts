import type { Difficulty, RecipeCatalogParams } from '../../../api/types'

export type DietFilter = 'Vegan' | 'Vegetarian' | 'GlutenFree' | 'LactoseFree'
export type RecipeSort = NonNullable<RecipeCatalogParams['sort']>

export const PAGE_SIZE = 24 // 2 або 3 колонки без «дірки» в останньому ряду

export const DIET_OPTIONS: { value: DietFilter; label: string }[] = [
  { value: 'Vegan', label: 'Веганське' },
  { value: 'Vegetarian', label: 'Вегетаріанське' },
  { value: 'GlutenFree', label: 'Без глютену' },
  { value: 'LactoseFree', label: 'Без лактози' },
]

export const SORT_OPTIONS: { value: RecipeSort; label: string }[] = [
  { value: 'Relevance', label: 'За релевантністю' },
  { value: 'Newest', label: 'Нові' },
  { value: 'Rating', label: 'За рейтингом' },
  { value: 'Popular', label: 'Популярні' },
  { value: 'Time', label: 'Найшвидші' },
]

export const TIME_OPTIONS = [15, 30, 45, 60, 90, 120]

/** Стан каталогу — це URL: його можна зберегти, надіслати, а «Назад» повертає попередні фільтри. */
export interface CatalogFilters {
  q: string
  category: string
  cuisine: string
  tag: string
  difficulty: Difficulty | ''
  maxMinutes: number | null
  diet: DietFilter[]
  withoutAllergens: string[]
  include: string[]
  exclude: string[]
  minRating: number | null
  verifiedOnly: boolean
  signatureOnly: boolean
  /** «Врахувати мій харчовий профіль» (лише для авторизованих) */
  useDietProfile: boolean
  sort: RecipeSort | ''
  page: number
}

const DIFFICULTIES: Difficulty[] = ['Easy', 'Medium', 'Hard']
const DIETS = DIET_OPTIONS.map((d) => d.value)
const SORTS = SORT_OPTIONS.map((s) => s.value)
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const positive = (value: string | null) => {
  const n = Number(value)
  return Number.isFinite(n) && n > 0 ? n : null
}

/** URL → фільтри; невідомі значення (ручне редагування адреси) просто ігноруються. */
export function parseFilters(params: URLSearchParams): CatalogFilters {
  const one = (key: string) => params.get(key)?.trim() ?? ''
  const many = (key: string) => [...new Set(params.getAll(key).map((v) => v.trim()).filter(Boolean))]
  const difficulty = one('difficulty')
  const sort = one('sort')

  return {
    q: one('q'),
    category: one('category'),
    cuisine: one('cuisine'),
    tag: one('tag'),
    difficulty: DIFFICULTIES.includes(difficulty as Difficulty) ? (difficulty as Difficulty) : '',
    maxMinutes: positive(params.get('maxMinutes')),
    diet: many('diet').filter((d): d is DietFilter => DIETS.includes(d as DietFilter)),
    withoutAllergens: many('withoutAllergens'),
    include: many('include').filter((id) => GUID.test(id)),
    exclude: many('exclude').filter((id) => GUID.test(id)),
    minRating: positive(params.get('minRating')),
    verifiedOnly: params.get('verifiedOnly') === 'true',
    signatureOnly: params.get('signatureOnly') === 'true',
    useDietProfile: params.get('useDietProfile') === 'true',
    sort: SORTS.includes(sort as RecipeSort) ? (sort as RecipeSort) : '',
    page: Math.floor(positive(params.get('page')) ?? 1),
  }
}

/** Фільтри → URL; значення за замовчуванням не пишемо, щоб адреса лишалася короткою. */
export function toSearchParams(filters: CatalogFilters): URLSearchParams {
  const params = new URLSearchParams()
  const set = (key: string, value: string | number | null | boolean) => {
    if (value === '' || value === null || value === false) return
    params.set(key, String(value))
  }
  set('q', filters.q.trim())
  set('category', filters.category)
  set('cuisine', filters.cuisine)
  set('tag', filters.tag)
  set('difficulty', filters.difficulty)
  set('maxMinutes', filters.maxMinutes)
  filters.diet.forEach((d) => params.append('diet', d))
  filters.withoutAllergens.forEach((a) => params.append('withoutAllergens', a))
  filters.include.forEach((id) => params.append('include', id))
  filters.exclude.forEach((id) => params.append('exclude', id))
  set('minRating', filters.minRating)
  set('verifiedOnly', filters.verifiedOnly)
  set('signatureOnly', filters.signatureOnly)
  set('useDietProfile', filters.useDietProfile)
  set('sort', filters.sort)
  if (filters.page > 1) params.set('page', String(filters.page))
  return params
}

export function toApiParams(filters: CatalogFilters): RecipeCatalogParams {
  return {
    q: filters.q || undefined,
    category: filters.category || undefined,
    cuisine: filters.cuisine || undefined,
    tag: filters.tag || undefined,
    difficulty: filters.difficulty || undefined,
    maxMinutes: filters.maxMinutes ?? undefined,
    diet: filters.diet,
    withoutAllergens: filters.withoutAllergens,
    include: filters.include,
    exclude: filters.exclude,
    minRating: filters.minRating ?? undefined,
    verifiedOnly: filters.verifiedOnly || undefined,
    signatureOnly: filters.signatureOnly || undefined,
    useDietProfile: filters.useDietProfile || undefined,
    sort: filters.sort || undefined,
    page: filters.page,
    pageSize: PAGE_SIZE,
  }
}

/** Скільки фільтрів увімкнено (для бейджа на кнопці «Фільтри» на телефоні); пошук і сортування — не фільтри. */
export function countActive(f: CatalogFilters): number {
  return (
    [f.category, f.cuisine, f.tag, f.difficulty].filter(Boolean).length +
    (f.maxMinutes ? 1 : 0) +
    f.diet.length +
    f.withoutAllergens.length +
    f.include.length +
    f.exclude.length +
    (f.minRating ? 1 : 0) +
    (f.verifiedOnly ? 1 : 0) +
    (f.signatureOnly ? 1 : 0) +
    (f.useDietProfile ? 1 : 0)
  )
}

export const EMPTY_FILTERS: CatalogFilters = parseFilters(new URLSearchParams())
