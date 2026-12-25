import type { NotificationDto } from '../../api/types'
import { DELETED_USER } from '../users/labels'

export interface NotificationView {
  /** Ім'я виділяється жирним; null — сповіщення від модерації */
  who: string | null
  text: string
  /** null — відкривати нічого: контент видалено або приховано */
  link: string | null
}

const PATHS = { Recipe: 'recipes', Post: 'blog', MenuSet: 'menus' } as const

/** Текст і посилання сповіщення. Формулювання — без «опублікував / опублікувала»: стать користувача невідома. */
export function describeNotification({ type, actor, target, subject }: NotificationDto): NotificationView {
  const title = target ? `«${target.title}»` : 'видалений запис'
  const page = target?.isAvailable ? `/${PATHS[target.kind]}/${target.slug}` : null
  const at = (hash: string) => (page ? `${page}#${hash}` : null)
  const who = actor?.displayName ?? DELETED_USER
  const what = subject === 'Comment' ? `ваш коментар до ${title}` : subject === 'Review' ? `ваш відгук до ${title}` : title
  // приховане автор бачить лише в редакторі; у коментаря й відгуку редактора немає
  const own = target && subject === 'Content' ? `/${PATHS[target.kind]}/${target.id}/edit` : null

  switch (type) {
    case 'NewRecipe':
      return { who, text: `: новий рецепт ${title}`, link: page }
    case 'NewPost':
      return { who, text: `: новий пост ${title}`, link: page }
    case 'NewMenuSet':
      return { who, text: `: новий сет меню ${title}`, link: page }
    case 'NewComment':
      return { who, text: ` коментує ${title}`, link: at('comments') }
    case 'CommentReply':
      return { who, text: ` відповідає на ваш коментар до ${title}`, link: at('comments') }
    case 'NewReview':
      return { who, text: `: новий відгук до ${title}`, link: at('reviews') }
    case 'ReviewReply':
      return { who, text: ` відповідає на ваш відгук до ${title}`, link: at('reviews') }
    case 'AuthorsChoice':
      return { who, text: `: ваш відгук до ${title} — «Вибір автора»`, link: at('reviews') }
    case 'NewFollower':
      return { who, text: ' підписується на вас', link: actor ? `/u/${actor.userName}` : null }
    case 'VerificationApproved':
      return { who: null, text: 'Заявку на верифікацію схвалено. Тепер вам доступні блог, сети меню та фірмові рецепти.', link: '/verification' }
    case 'VerificationRejected':
      return { who: null, text: 'Заявку на верифікацію відхилено.', link: '/verification' }
    case 'ContentHidden':
      return { who: null, text: `Модерація приховала ${what}.`, link: own }
    case 'AppealRejected':
      return { who: null, text: `Повторна перевірка: ${title} лишається прихованим.`, link: own }
    case 'ContentRestored':
      return { who: null, text: `Модерація повернула на сайт ${what}.`, link: page }
    case 'ContentDeleted':
      return { who: null, text: `Модерація видалила ${what}.`, link: null }
    case 'Warning':
      return { who: null, text: 'Попередження від модерації. Повторне порушення може призвести до блокування.', link: '/rules' }
    case 'Blocked':
      return { who: null, text: 'Ваш акаунт було заблоковано.', link: '/rules' }
    case 'IngredientRejected':
      return { who: null, text: 'Запропонований вами інгредієнт відхилено. Якщо він є у ваших рецептах, оберіть інший.', link: '/studio' }
  }
}
