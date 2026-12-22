import { plural } from '../../lib/plural'

export const MAX_REVIEW_PHOTOS = 5
export const REVIEW_TEXT_MAX = 2000
export const REPLY_TEXT_MAX = 1000

/** Підказка під зірками у формі */
export const RATING_HINTS: Record<number, string> = {
  1: 'Не вийшло',
  2: 'Так собі',
  3: 'Нормально',
  4: 'Смачно',
  5: 'Чудово!',
}

export const ratingsLabel = (n: number) => `${n} ${plural(n, ['оцінка', 'оцінки', 'оцінок'])}`

/** 4.5 → «4,5» */
export const formatAverage = (value: number) => value.toLocaleString('uk-UA', { maximumFractionDigits: 1, minimumFractionDigits: 1 })
