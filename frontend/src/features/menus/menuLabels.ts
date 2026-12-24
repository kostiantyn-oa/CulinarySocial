import type { CookingTime, MenuLayout } from '../../api/types'
import { plural } from '../../lib/plural'
import { formatMinutes } from '../recipes/labels'

/** «Субота», а для дня без назви — «День 3» */
export const sectionTitle = (layout: MenuLayout, title: string | null, index: number) =>
  title?.trim() || (layout === 'Days' ? `День ${index + 1}` : `Секція ${index + 1}`)

/** null — час не вказано; «від» — у частини рецептів часу немає */
export const formatCookingTime = (time: CookingTime) =>
  time.minutes === null ? null : `${time.isPartial ? 'від ' : ''}${formatMinutes(time.minutes)}`

export const dishes = (n: number) => `${n} ${plural(n, ['страва', 'страви', 'страв'])}`
export const days = (n: number) => `${n} ${plural(n, ['день', 'дні', 'днів'])}`
export const guestsGenitive = (n: number) => `${n} ${plural(n, ['гостя', 'гостей', 'гостей'])}`
