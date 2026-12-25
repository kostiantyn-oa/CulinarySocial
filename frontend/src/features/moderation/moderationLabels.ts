import type { ModeratedItemDto, ModerationActionType, ModerationTargetType, ReportReason, SanctionType } from '../../api/types'

export const REASON_MAX = 400
export const COMMENT_MAX = 500

export const REASON_LABELS: Record<ReportReason, string> = {
  Spam: 'Спам або реклама',
  Offensive: 'Образливий контент',
  Plagiarism: 'Плагіат',
  WrongCategory: 'Неправильна категорія',
  Other: 'Інше',
}

export const TARGET_LABELS: Record<ModerationTargetType, string> = {
  Recipe: 'Рецепт',
  Post: 'Пост',
  MenuSet: 'Сет меню',
  Comment: 'Коментар',
  Review: 'Відгук',
  User: 'Профіль',
  Ingredient: 'Інгредієнт',
}

export const SANCTION_LABELS: Record<SanctionType, string> = {
  Warning: 'Попередження',
  TemporaryBlock: 'Тимчасове блокування',
  PermanentBlock: 'Постійне блокування',
}

export const ACTION_LABELS: Record<ModerationActionType, string> = {
  ReportsRejected: 'Скарги відхилено',
  AutoHidden: 'Приховано автоматично',
  ContentHidden: 'Приховано',
  ContentDeleted: 'Видалено',
  ContentRestored: 'Повернуто на сайт',
  AppealRejected: 'Повторну перевірку відхилено',
  UserWarned: 'Попередження',
  UserBlocked: 'Заблоковано',
  UserUnblocked: 'Розблоковано',
  VerificationApproved: 'Верифікацію схвалено',
  VerificationRejected: 'Верифікацію відхилено',
  IngredientApproved: 'Інгредієнт схвалено',
  IngredientRejected: 'Інгредієнт відхилено',
  IngredientMerged: "Інгредієнт об'єднано",
  RolesChanged: 'Ролі змінено',
}

/** Адреса об'єкта для модератора: приховане він бачить, видалене — ні. */
export function itemLink(item: ModeratedItemDto): string | null {
  if (item.type === 'User') return item.author ? `/u/${item.author.userName}` : null
  if (!item.link || (item.isDeleted && item.link.id === item.id)) return null
  const page = `/${{ Recipe: 'recipes', Post: 'blog', MenuSet: 'menus' }[item.link.kind]}/${item.link.slug}`
  return item.type === 'Comment' ? `${page}#comments` : item.type === 'Review' ? `${page}#reviews` : page
}
