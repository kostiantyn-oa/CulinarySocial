import EditOutlined from '@mui/icons-material/EditOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useParams } from 'react-router-dom'
import { postsApi } from '../api/posts'
import { getErrorMessage, getProblem } from '../api/problem'
import type { BlogPostDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ShareButton } from '../components/ShareButton'
import { ArticleContent } from '../features/blog/ArticleContent'
import { CommentsSection } from '../features/comments/CommentsSection'
import { LikeToggle } from '../features/likes/LikeToggle'
import { HiddenNotice } from '../features/moderation/HiddenNotice'
import { ReportActions } from '../features/moderation/ReportActions'
import { FollowButton } from '../features/users/FollowButton'
import { UserAvatar, UserName } from '../features/users/UserLabel'
import { formatDate } from '../lib/date'

/** /blog/:slug — пост із вбудованими рецептами, лайком і коментарями. */
export default function BlogPostPage() {
  const { slug = '' } = useParams()
  const queryClient = useQueryClient()
  const { data: post, isPending, isError, error } = useQuery({
    queryKey: ['posts', 'detail', slug],
    queryFn: () => postsApi.getBySlug(slug),
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })
  useDocumentTitle(post?.title ?? (isError ? 'Пост не знайдено' : undefined))

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження поста" />
      </Box>
    )
  }
  if (isError) {
    const notFound = getProblem(error)?.status === 404
    return (
      <Alert severity={notFound ? 'info' : 'error'} action={<Button component={RouterLink} to="/blog">До блогу</Button>}>
        {notFound ? 'Пост не знайдено. Можливо, його видалили або ще не опублікували.' : getErrorMessage(error)}
      </Alert>
    )
  }

  const published = post.status === 'Published'
  return (
    <Stack spacing={4} component="article" sx={{ maxWidth: 800, mx: 'auto', width: '100%' }}>
      {post.status === 'Hidden' && <HiddenNotice type="Post" id={post.id} isOwner={post.isOwner} />}
      {post.status === 'Draft' && <Alert severity="info">Це чернетка — її бачите лише ви. Опублікуйте пост у редакторі, щоб його побачили інші.</Alert>}

      <Stack spacing={2}>
        {post.tags.length > 0 && (
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {post.tags.map((tag) => (
              <Chip key={tag.slug} size="small" variant="outlined" label={`#${tag.name}`} clickable component={RouterLink} to={`/blog?tag=${tag.slug}`} />
            ))}
          </Stack>
        )}
        <Typography variant="h3" component="h1" sx={{ fontSize: { xs: '2rem', md: '2.6rem' }, fontWeight: 700, overflowWrap: 'anywhere' }}>
          {post.title}
        </Typography>
        <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
          <UserAvatar user={post.author} />
          <div>
            <UserName user={post.author} />
            <Typography variant="body2" color="textSecondary">
              {post.publishedAt && `${formatDate(post.publishedAt)} · `}
              {post.readingMinutes} хв читання
            </Typography>
          </div>
          {!post.isOwner && (
            <Box sx={{ ml: { sm: 'auto' } }}>
              <FollowButton userId={post.author.id} isFollowing={post.isAuthorFollowedByMe} size="small" />
            </Box>
          )}
        </Stack>
      </Stack>

      {post.cover && (
        <Box
          component="img"
          src={post.cover.url}
          alt=""
          width={post.cover.width}
          height={post.cover.height}
          sx={{ display: 'block', width: '100%', height: 'auto', maxHeight: '70vh', objectFit: 'cover', borderRadius: 1 }}
        />
      )}

      {post.contentHtml ? (
        <ArticleContent html={post.contentHtml} images={post.images} recipes={post.recipes} title={post.title} />
      ) : (
        <Typography color="textSecondary">Тексту ще немає.</Typography>
      )}

      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', displayPrint: 'none' }}>
        {published && (
          <LikeToggle
            isLiked={post.isLikedByMe}
            likesCount={post.likesCount}
            request={(like) => (like ? postsApi.like(post.id) : postsApi.unlike(post.id))}
            onChanged={(result) => {
              queryClient.setQueryData<BlogPostDto>(['posts', 'detail', slug], (old) =>
                old ? { ...old, isLikedByMe: result.isLiked, likesCount: result.likesCount } : old,
              )
              void queryClient.invalidateQueries({ queryKey: ['posts', 'list'], refetchType: 'none' })
            }}
          />
        )}
        {published && <ShareButton title={post.title} />}
        {published && (
          <ReportActions type="Post" id={post.id} isOwn={post.isOwner} onModerated={() => void queryClient.invalidateQueries({ queryKey: ['posts'] })} />
        )}
        {post.isOwner && (
          <Button variant="outlined" startIcon={<EditOutlined />} component={RouterLink} to={`/blog/${post.id}/edit`}>
            Редагувати
          </Button>
        )}
      </Stack>

      {published && <CommentsSection key={post.id} target={{ postId: post.id }} />}
    </Stack>
  )
}
