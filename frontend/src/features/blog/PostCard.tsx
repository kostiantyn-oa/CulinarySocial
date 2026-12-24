import type { ReactNode } from 'react'
import ArticleOutlined from '@mui/icons-material/ArticleOutlined'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardActions from '@mui/material/CardActions'
import CardContent from '@mui/material/CardContent'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { BlogPostCardDto } from '../../api/types'
import { formatDate } from '../../lib/date'

interface PostCardProps {
  post: BlogPostCardDto
  href?: string
  /** Мітка над назвою (статус у Студії) */
  badge?: ReactNode
  actions?: ReactNode
  showAuthor?: boolean
}

/** Картка поста: блог, профіль, Студія, головна, стрічка. */
export function PostCard({ post, href, badge, actions, showAuthor = true }: PostCardProps) {
  return (
    <Card sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <CardActionArea component={RouterLink} to={href ?? `/blog/${post.slug}`} sx={{ flexGrow: 1, display: 'flex', flexDirection: 'column', alignItems: 'stretch' }}>
        {post.cover ? (
          <Box component="img" src={post.cover.url} alt="" loading="lazy" sx={{ display: 'block', width: '100%', aspectRatio: '16 / 9', objectFit: 'cover', bgcolor: 'action.hover' }} />
        ) : (
          <Box sx={{ aspectRatio: '16 / 9', display: 'grid', placeItems: 'center', bgcolor: 'action.hover', color: 'text.disabled' }}>
            <ArticleOutlined fontSize="large" />
          </Box>
        )}
        <CardContent sx={{ flexGrow: 1 }}>
          <Stack spacing={1}>
            {badge && <Box>{badge}</Box>}
            <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600, lineHeight: 1.3, overflowWrap: 'anywhere' }}>
              {post.title}
            </Typography>
            {post.excerpt && (
              <Typography
                variant="body2"
                color="textSecondary"
                sx={{ display: '-webkit-box', WebkitLineClamp: 3, WebkitBoxOrient: 'vertical', overflow: 'hidden', overflowWrap: 'anywhere' }}
              >
                {post.excerpt}
              </Typography>
            )}
            {showAuthor && (
              <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                <Typography variant="body2">{post.author.displayName}</Typography>
                {post.author.isVerified && <VerifiedOutlined sx={{ fontSize: 16 }} color="primary" aria-label="Верифікований кухар" />}
              </Stack>
            )}
            <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', color: 'text.secondary', flexWrap: 'wrap' }}>
              {post.publishedAt && <Typography variant="body2">{formatDate(post.publishedAt)}</Typography>}
              <Typography variant="body2">{post.readingMinutes} хв читання</Typography>
              {post.likesCount > 0 && (
                <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                  <FavoriteBorderOutlined sx={{ fontSize: 16 }} />
                  <Typography variant="body2">{post.likesCount}</Typography>
                </Stack>
              )}
            </Stack>
          </Stack>
        </CardContent>
      </CardActionArea>
      {actions && <CardActions sx={{ pt: 0 }}>{actions}</CardActions>}
    </Card>
  )
}
