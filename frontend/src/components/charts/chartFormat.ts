/** «2026-12-24» — календарний день, а не момент часу: полудень не дасть йому «з'їхати» в іншому поясі. */
const toDate = (day: string) => new Date(`${day}T12:00:00`)

/** «24.12» — підпис осі */
export const formatDay = (day: string) => toDate(day).toLocaleDateString('uk-UA', { day: '2-digit', month: '2-digit' })

/** «24 грудня» */
export const formatFullDay = (day: string) => toDate(day).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long' })

/** Вертикальна вісь для кількостей: від нуля, 2–5 поділок із круглим цілим кроком (1, 2, 5, 10, 20, 50…). */
export function countScale(max: number): { domain: [number, number]; ticks: number[] } {
  let step = 1
  for (let power = 1; ; power *= 10) {
    const found = [1, 2, 5].map((n) => n * power).find((s) => max / s <= 5)
    if (found) {
      step = found
      break
    }
  }
  const count = Math.max(2, Math.ceil(max / step))
  return { domain: [0, count * step], ticks: Array.from({ length: count + 1 }, (_, i) => i * step) }
}
