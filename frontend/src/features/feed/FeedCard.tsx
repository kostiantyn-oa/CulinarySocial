import Typography from '@mui/material/Typography'
import type { FeedItemDto } from '../../api/types'
import { formatDate } from '../../lib/date'
import { PostCard } from '../blog/PostCard'
import { MenuCard } from '../menus/MenuCard'
import { RecipeCard } from '../recipes/RecipeCard'

const TYPE_LABELS: Record<FeedItemDto['type'], string> = { Recipe: 'Рецепт', Post: 'Пост', MenuSet: 'Сет меню' }

/** Запис стрічки підписок: рецепт, пост або сет меню — кожен своєю карткою, з видом і датою. */
export function FeedCard({ item }: { item: FeedItemDto }) {
  const badge = (
    <Typography variant="body2" color="textSecondary">
      {/* на картці поста дата вже є */}
      {item.type === 'Post' ? TYPE_LABELS.Post : `${TYPE_LABELS[item.type]} · ${formatDate(item.publishedAt)}`}
    </Typography>
  )
  if (item.recipe) return <RecipeCard recipe={item.recipe} badge={badge} />
  if (item.post) return <PostCard post={item.post} badge={badge} />
  if (item.menu) return <MenuCard menu={item.menu} badge={badge} />
  return null
}
