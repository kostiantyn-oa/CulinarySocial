import { useState } from 'react'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import Link from '@mui/material/Link'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { usersApi } from '../../api/users'
import { ReviewCard } from './ReviewCard'

const PAGE_SIZE = 10

/** Вкладка «Відгуки» профілю: відгук + рецепт, до якого він написаний. Дії — на сторінці рецепта. */
export function UserReviewsList({ userName, isMe }: { userName: string; isMe: boolean }) {
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['users', userName, 'reviews', page],
    queryFn: () => usersApi.reviews(userName, page, PAGE_SIZE),
    placeholderData: keepPreviousData,
  })

  if (isPending) return <CircularProgress aria-label="Завантаження відгуків" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  if (data.items.length === 0) {
    return <Typography color="text.secondary">{isMe ? 'Ви ще не залишили жодного відгуку.' : 'Відгуків поки немає.'}</Typography>
  }

  const pages = Math.ceil(data.totalCount / PAGE_SIZE)
  return (
    <Stack spacing={1} sx={{ maxWidth: 760, opacity: isFetching ? 0.6 : 1 }}>
      {data.items.map(({ review, recipe }) => (
        <Box key={review.id}>
          <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', pt: 2 }}>
            {recipe.cover ? (
              <Box component="img" src={recipe.cover.url} alt="" sx={{ width: 48, height: 48, objectFit: 'cover', borderRadius: 1 }} />
            ) : (
              <Box sx={{ width: 48, height: 48, display: 'grid', placeItems: 'center', bgcolor: 'action.hover', borderRadius: 1, color: 'text.disabled' }}>
                <RestaurantOutlined fontSize="small" />
              </Box>
            )}
            <Link component={RouterLink} to={`/recipes/${recipe.slug}#reviews`} underline="hover" sx={{ fontWeight: 600 }}>
              {recipe.title}
            </Link>
          </Stack>
          <ReviewCard review={review} readOnly />
        </Box>
      ))}
      {pages > 1 && <Pagination count={pages} page={page} onChange={(_, p) => setPage(p)} sx={{ alignSelf: 'center', pt: 1 }} />}
    </Stack>
  )
}
