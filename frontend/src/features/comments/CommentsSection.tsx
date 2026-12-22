import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Pagination from '@mui/material/Pagination'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation, useNavigate } from 'react-router-dom'
import { commentsApi } from '../../api/comments'
import { getErrorMessage } from '../../api/problem'
import type { CommentTarget } from '../../api/types'
import { useScrollToHash } from '../../app/useScrollToHash'
import { ConfirmEmailNotice } from '../auth/ConfirmEmailNotice'
import { useAuth } from '../auth/useAuth'
import { hasRole } from '../auth/useCurrentUser'
import { CommentForm } from './CommentForm'
import { CommentThread } from './CommentThread'

const PAGE_SIZE = 20

/** Блок «Коментарі». Не залежить від рецептів: на етапі 8 його ж використають блог і сети меню. */
export function CommentsSection({ target }: { target: CommentTarget }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)

  const { data, isPending, isError, error } = useQuery({
    queryKey: ['comments', target, { page, user: user?.id ?? null }],
    queryFn: () => commentsApi.list(target, page, PAGE_SIZE),
    placeholderData: keepPreviousData,
  })
  useScrollToHash('comments', !isPending)

  const pages = Math.max(1, Math.ceil((data?.totalCount ?? 0) / PAGE_SIZE))
  // видалили останній коментар на останній сторінці — переходимо на попередню
  if (data && page > pages) setPage(pages)

  const refresh = () => queryClient.invalidateQueries({ queryKey: ['comments', target] })
  const loginUrl = `/login?returnUrl=${encodeURIComponent(`${location.pathname}#comments`)}`
  const requireUser = () => {
    if (user) return true
    navigate(loginUrl)
    return false
  }

  return (
    <Box component="section" id="comments" aria-labelledby="comments-title" sx={{ scrollMarginTop: 80, maxWidth: 860, displayPrint: 'none' }}>
      <Typography id="comments-title" variant="h5" component="h2" sx={{ fontWeight: 700, mb: 2 }}>
        Коментарі{data && data.commentsCount > 0 ? ` (${data.commentsCount})` : ''}
      </Typography>

      {!user && (
        <Button variant="outlined" component={RouterLink} to={loginUrl}>
          Увійти, щоб коментувати
        </Button>
      )}
      {user && !user.emailConfirmed && <ConfirmEmailNotice email={user.email} text="Підтвердьте email, щоб коментувати." />}
      {user?.emailConfirmed && (
        <CommentForm
          label="Ваш коментар"
          submitLabel="Надіслати"
          onSubmit={async (text) => {
            await commentsApi.create(target, text)
            setPage(1) // новіші — першими
            await refresh()
          }}
        />
      )}

      {isPending && <CircularProgress aria-label="Завантаження коментарів" sx={{ mt: 2 }} />}
      {isError && (
        <Alert severity="error" sx={{ mt: 2 }}>
          {getErrorMessage(error)}
        </Alert>
      )}
      {data?.items.length === 0 && (
        <Typography color="text.secondary" sx={{ mt: 2 }}>
          Коментарів ще немає. Запитайте щось у автора або поділіться порадою.
        </Typography>
      )}

      {data?.items.map((root) => (
        <CommentThread
          key={root.id}
          root={root}
          target={target}
          canModerate={hasRole(user, 'Moderator') || hasRole(user, 'Admin')}
          canReply={!user || user.emailConfirmed}
          requireUser={requireUser}
          onChanged={() => void refresh()}
        />
      ))}

      {pages > 1 && (
        <Pagination
          count={pages}
          page={page}
          onChange={(_, p) => {
            setPage(p)
            document.getElementById('comments')?.scrollIntoView({ behavior: 'smooth' })
          }}
          sx={{ mt: 2, display: 'flex', justifyContent: 'center' }}
        />
      )}
    </Box>
  )
}
