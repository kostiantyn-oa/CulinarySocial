import { studioApi } from '../../api/studio'
import { PostCard } from '../blog/PostCard'
import { StudioContentList } from './StudioContentList'

/** Студія → «Блог»: власні пости кухаря. */
export function StudioPosts() {
  return (
    <StudioContentList
      name="posts"
      basePath="/blog"
      load={(params) => studioApi.posts(params).then((r) => ({ list: r.posts, counts: r.counts }))}
      renderCard={(post, props) => <PostCard post={post} showAuthor={false} {...props} />}
      emptyText="Ви ще нічого не написали. Розкажіть історію страви чи поділіться технікою."
    />
  )
}
