import type { AdaptationDiet, Diet, SubstituteReason } from '../../api/types'
import { plural } from '../../lib/plural'

export const REASONS: { value: SubstituteReason; label: string }[] = [
  { value: 'NotAvailable', label: 'Немає вдома' },
  { value: 'Allergy', label: 'Алергія' },
  { value: 'Dislike', label: 'Не люблю' },
]

export const DIET_OPTIONS: { value: AdaptationDiet; label: string }[] = [
  { value: 'MyProfile', label: 'За моїм профілем' },
  { value: 'Vegan', label: 'Веганська' },
  { value: 'Vegetarian', label: 'Вегетаріанська' },
  { value: 'GlutenFree', label: 'Без глютену' },
  { value: 'LactoseFree', label: 'Без лактози' },
  { value: 'Lenten', label: 'Пісна' },
  { value: 'Lighter', label: 'Легша' },
]

/** Родовий відмінок для назв версій: «без глютену». Ключі — коди 14 алергенів довідника */
const WITHOUT: Record<string, string> = {
  gluten: 'глютену',
  crustaceans: 'ракоподібних',
  eggs: 'яєць',
  fish: 'риби',
  peanuts: 'арахісу',
  soy: 'сої',
  milk: 'молока',
  nuts: 'горіхів',
  celery: 'селери',
  mustard: 'гірчиці',
  sesame: 'кунжуту',
  sulphites: 'сульфітів',
  lupin: 'люпину',
  molluscs: 'молюсків',
}

/** ['milk', 'nuts'] → «без молока, без горіхів»; порожньо — нічого назвати */
export const withoutAllergens = (slugs: string[]) =>
  slugs
    .map((s) => WITHOUT[s])
    .filter(Boolean)
    .map((name) => `без ${name}`)
    .join(', ')

export const replacementTitle = (from: string, to: string) => `${from.toLowerCase()} → ${to.toLowerCase()}`

const dietLabel = (diet: AdaptationDiet) => DIET_OPTIONS.find((o) => o.value === diet)!.label.toLowerCase()

/** Назва версії за замовчуванням — користувач може її змінити */
export const dietTitle = (diet: AdaptationDiet, myAllergens: string[], myDiets: Diet[]) =>
  diet === 'MyProfile' ? withoutAllergens(myAllergens) || myDiets.map(dietLabel).join(', ') || 'моя версія' : dietLabel(diet)

/** «на 4 порції», «на 1 порцію» */
export const forServings = (n: number) => `на ${n} ${plural(n, ['порцію', 'порції', 'порцій'])}`

/** Час оновлення ліміту в часовому поясі користувача: опівночі за UTC — це 02:00 або 03:00 у Києві */
export const formatTime = (iso: string) => new Date(iso).toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit' })
