import type { SanctionInput, SanctionType } from '../../api/types'

export const MAX_DAYS = 365

/** Стан полів санкції у формі: дні — рядок, поки користувач друкує. */
export interface SanctionDraft {
  type: SanctionType | 'None'
  days: string
}

/** null — без санкції; рядок — текст помилки. */
export function parseSanction({ type, days }: SanctionDraft): SanctionInput | null | string {
  if (type === 'None') return null
  if (type !== 'TemporaryBlock') return { type, days: null }
  const value = Number(days)
  return Number.isInteger(value) && value >= 1 && value <= MAX_DAYS ? { type, days: value } : `Блокування — від 1 до ${MAX_DAYS} днів.`
}
