/** Різниця числом, а не відсотками: «+300 %» від одного лайка лише вводить в оману. */
export function metricDifference(value: number, before: number) {
  if (value === before) return 'Як і за попередній період'
  const delta = Math.abs(value - before).toLocaleString('uk-UA')
  return value > before ? `↑ на ${delta} більше, ніж раніше` : `↓ на ${delta} менше, ніж раніше`
}
