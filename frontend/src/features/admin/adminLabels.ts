import type { AdminDictionaryType, AdminUserFilter, AiRequestType, Role, UnitGroup } from '../../api/types'

export const ROLE_LABELS: Record<Role, string> = {
  User: 'Користувач',
  Chef: 'Кухар',
  Moderator: 'Модератор',
  Admin: 'Адміністратор',
}

/** Ролі, які можна надати чи зняти, і що вони дають */
export const EDITABLE_ROLES: { role: Role; hint: string }[] = [
  { role: 'Chef', hint: 'Бейдж верифікації, блог, сети меню, статистика. Зазвичай її дає схвалена заявка.' },
  { role: 'Moderator', hint: 'Скарги, верифікація кухарів, нові інгредієнти, санкції.' },
  { role: 'Admin', hint: 'Усе, що й модератор, а також ця панель.' },
]

export const USER_FILTERS: Record<AdminUserFilter, string> = {
  All: 'Усі',
  Chefs: 'Кухарі',
  Moderators: 'Модератори',
  Admins: 'Адміністратори',
  Blocked: 'Заблоковані',
  Deactivated: 'Видалені акаунти',
}

export type DictionaryTab = 'ingredients' | AdminDictionaryType

export const DICTIONARY_LABELS: Record<DictionaryTab, string> = {
  ingredients: 'Інгредієнти',
  categories: 'Категорії рецептів',
  cuisines: 'Кухні',
  tags: 'Теги',
  units: 'Одиниці виміру',
  'ingredient-categories': 'Категорії інгредієнтів',
}

/** Базова одиниця групи; null — кількості не перераховуються */
export const UNIT_GROUPS: Record<UnitGroup, { label: string; base: string | null }> = {
  Mass: { label: 'Маса', base: 'г' },
  Volume: { label: "Об'єм", base: 'мл' },
  Piece: { label: 'Штуки', base: null },
  Other: { label: 'Інше', base: null },
}

export const AI_TYPE_LABELS: Record<AiRequestType, string> = {
  Substitute: 'Заміна інгредієнта',
  DietAdapt: 'Адаптація під дієту',
  ScalingTips: 'Поради до порцій',
  Ask: 'Запитання про рецепт',
  SearchByDescription: 'Пошук за описом',
  ParseIngredients: 'Розбір списку продуктів',
  RecognizePhoto: 'Фото холодильника',
}
