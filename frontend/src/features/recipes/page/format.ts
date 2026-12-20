const METRIC_UNITS = new Set(['г', 'кг', 'мл', 'л'])
const FRACTIONS: Record<string, string> = { '0.25': '¼', '0.5': '½', '0.75': '¾' }
const numberFormat = new Intl.NumberFormat('uk-UA', { maximumFractionDigits: 2 })

/**
 * Кількість для людини: «1,5 кг», «½ ч. л.», «1¾ скл.».
 * Дроби — лише для ложок, склянок, штук (так пишуть у рецептах), для г/мл — десяткові.
 */
export function formatAmount(amount: number, unitAbbreviation?: string | null): string {
  if (!unitAbbreviation || !METRIC_UNITS.has(unitAbbreviation)) {
    const whole = Math.floor(amount)
    const fraction = FRACTIONS[String(Math.round((amount - whole) * 100) / 100)]
    if (fraction && amount < 20) return whole === 0 ? fraction : `${whole}${fraction}`
  }
  return numberFormat.format(amount)
}

export function formatNumber(value: number): string {
  return numberFormat.format(value)
}

/** 300 → «5:00», 3725 → «1:02:05» */
export function formatTimer(totalSeconds: number): string {
  const s = Math.max(0, Math.round(totalSeconds))
  const hours = Math.floor(s / 3600)
  const minutes = Math.floor((s % 3600) / 60)
  const seconds = String(s % 60).padStart(2, '0')
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${seconds}` : `${minutes}:${seconds}`
}
