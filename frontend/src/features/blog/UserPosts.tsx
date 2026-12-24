import { postsApi } from '../../api/posts'
import { PagedGrid } from '../../components/PagedGrid'
import { PostCard } from './PostCard'

/** Вкладка «Блог» у профілі кухаря. */
export function UserPosts({ userName, isMe }: { userName: string; isMe: boolean }) {
  return (
    <PagedGrid
      queryKey={['posts', 'list', { author: userName }]}
      load={(params) => postsApi.list({ author: userName, ...params })}
      renderItem={(post) => <PostCard post={post} showAuthor={false} />}
      emptyText={isMe ? 'Ви ще не опублікували жодного поста.' : 'Постів поки немає.'}
    />
  )
}
