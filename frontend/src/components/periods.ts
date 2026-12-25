import type { StatsDays } from '../api/types'

export const PERIODS: StatsDays[] = [7, 30, 90]

/** Період з адреси сторінки (?days=30) або типовий. */
export const readPeriod = (value: string | null, fallback: StatsDays): StatsDays => PERIODS.find((d) => String(d) === value) ?? fallback
