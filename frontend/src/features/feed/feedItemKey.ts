import type { FeedItemDto } from '../../api/types'

/** Стабільний ключ запису стрічки: id рецепта, поста чи сету. */
export const feedItemKey = (item: FeedItemDto) => (item.recipe ?? item.post ?? item.menu)!.id
