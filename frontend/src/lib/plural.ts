/**
 * Українська множина: plural(5, ['рецепт', 'рецепти', 'рецептів']) → «рецептів».
 * Форми: 1 / 2–4 / 5–20 (і 11–14 завжди третя форма).
 */
export function plural(n: number, [one, few, many]: readonly [string, string, string]): string {
  const mod10 = Math.abs(n) % 10
  const mod100 = Math.abs(n) % 100
  if (mod10 === 1 && mod100 !== 11) return one
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few
  return many
}
