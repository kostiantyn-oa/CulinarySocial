import { useEffect } from 'react'
import { recipesApi } from '../../../api/recipes'
import type { RecipeDetailDto } from '../../../api/types'
import { useAuth } from '../../auth/useAuth'

const STORAGE_KEY = 'culinarysocial.views'

/** Чи це перший перегляд рецепта в цьому браузері за сьогодні; якщо так — запам'ятовує. */
function markViewed(recipeId: string): boolean {
  const today = new Date().toLocaleDateString('sv-SE') // yyyy-mm-dd
  try {
    const stored = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as { day: string; ids: string[] } | null
    const ids = stored?.day === today && Array.isArray(stored.ids) ? stored.ids : [] // учорашній список відкидаємо
    if (ids.includes(recipeId)) return false
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ day: today, ids: [...ids, recipeId] }))
    return true
  } catch {
    return false // сховище недоступне: краще не порахувати перегляд, ніж рахувати кожне оновлення сторінки
  }
}

/** Рахує перегляд для статистики автора: опублікований чужий рецепт, раз на день із браузера. */
export function useRegisterView(recipe: RecipeDetailDto | undefined) {
  // поки сесія відновлюється, автора ще не впізнати — і він нарахував би перегляд сам собі
  const { status } = useAuth()
  const id = status !== 'loading' && recipe && recipe.status === 'Published' && !recipe.isOwner ? recipe.id : null
  useEffect(() => {
    if (id && markViewed(id)) {
      recipesApi.registerView(id).catch(() => undefined) // статистика не варта повідомлення про помилку
    }
  }, [id])
}
