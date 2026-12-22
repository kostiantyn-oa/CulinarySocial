import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { reviewsApi } from '../../api/reviews'
import type { RecipeDetailDto, ReviewDto } from '../../api/types'
import { useScrollToHash } from '../../app/useScrollToHash'
import { useNotify } from '../../components/notify/useNotify'
import { ConfirmEmailNotice } from '../auth/ConfirmEmailNotice'
import { hasRole } from '../auth/useCurrentUser'
import { useAuth } from '../auth/useAuth'
import { RatingSummary } from './RatingSummary'
import { ReviewCard } from './ReviewCard'
import { ReviewForm } from './ReviewForm'
import { ReviewPhotosGallery } from './ReviewPhotosGallery'

const PAGE_SIZE = 10

/**
 * Блок «Відгуки» на сторінці рецепта: розподіл оцінок, галерея «Як це вийшло в інших»,
 * форма (або підказка, чому її немає), мій відгук окремо зверху, далі список.
 */
export function ReviewsSection({ recipe }: { recipe: RecipeDetailDto }) {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [rating, setRating] = useState<number | undefined>()
  const [withPhotos, setWithPhotos] = useState(false)
  const [page, setPage] = useState(1)

  const { data, isPending, isError, error } = useQuery({
    queryKey: ['reviews', recipe.id, { rating, withPhotos, page, user: user?.id ?? null }],
    queryFn: () => reviewsApi.forRecipe(recipe.id, { rating, withPhotos, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  })

  useScrollToHash('reviews', !isPending)

  // Після змін: відгуки, галерея й рейтинг у шапці рецепта
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['reviews', recipe.id] })
    void queryClient.invalidateQueries({ queryKey: ['recipes', 'detail', recipe.slug] })
    for (const key of ['users', 'feed', 'home']) void queryClient.invalidateQueries({ queryKey: [key] })
  }

  const changeFilter = (next: { rating?: number; withPhotos?: boolean }) => {
    if ('rating' in next) setRating(next.rating)
    if (next.withPhotos !== undefined) setWithPhotos(next.withPhotos)
    setPage(1)
  }

  return (
    <Box component="section" id="reviews" aria-labelledby="reviews-title" sx={{ scrollMarginTop: 80, displayPrint: 'none' }}>
      <Typography id="reviews-title" variant="h5" component="h2" sx={{ fontWeight: 700, mb: 2 }}>
        Відгуки
      </Typography>

      {isPending && <CircularProgress aria-label="Завантаження відгуків" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {data && (
        <Grid container spacing={4}>
          <Grid size={{ xs: 12, md: 4 }}>
            <Stack spacing={3}>
              <RatingSummary summary={data.summary} selected={rating} onSelect={(r) => changeFilter({ rating: r })} />
              <ReviewPhotosGallery recipeId={recipe.id} total={data.summary.photosCount} />
            </Stack>
          </Grid>

          <Grid size={{ xs: 12, md: 8 }}>
            <Stack spacing={2}>
              <WriteReviewBlock
                recipe={recipe}
                canReview={data.canReview}
                isRecipeAuthor={data.isRecipeAuthor}
                hasMyReview={data.myReview !== null}
                onCreated={refresh}
              />

              {data.myReview && (
                <Paper variant="outlined" sx={{ px: 2, '& > article': { borderBottom: 0 } }}>
                  <ReviewCard review={data.myReview} recipeAuthor={recipe.author} canModerate={hasRole(user, 'Moderator') || hasRole(user, 'Admin')} onChanged={refresh} />
                </Paper>
              )}

              {data.summary.count > 0 && (
                <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                  {rating !== undefined && <Chip label={`${rating} ★`} onDelete={() => changeFilter({ rating: undefined })} color="primary" variant="outlined" />}
                  <Chip
                    label="З фото"
                    clickable
                    disabled={data.summary.photosCount === 0}
                    color={withPhotos ? 'primary' : 'default'}
                    variant={withPhotos ? 'filled' : 'outlined'}
                    onClick={() => changeFilter({ withPhotos: !withPhotos })}
                    aria-pressed={withPhotos}
                  />
                </Stack>
              )}

              <ReviewsList
                items={data.reviews.items.filter((r) => r.id !== data.myReview?.id)}
                empty={rating === undefined && !withPhotos ? null : data.myReview ? 'Інших відгуків за цим фільтром немає.' : 'Немає відгуків за цим фільтром.'}
                recipe={recipe}
                isRecipeAuthor={data.isRecipeAuthor}
                canModerate={hasRole(user, 'Moderator') || hasRole(user, 'Admin')}
                onChanged={refresh}
              />

              {data.reviews.totalCount > PAGE_SIZE && (
                <Pagination
                  count={Math.ceil(data.reviews.totalCount / PAGE_SIZE)}
                  page={page}
                  onChange={(_, p) => {
                    setPage(p)
                    document.getElementById('reviews')?.scrollIntoView({ behavior: 'smooth' })
                  }}
                  sx={{ alignSelf: 'center' }}
                />
              )}
            </Stack>
          </Grid>
        </Grid>
      )}
    </Box>
  )
}

interface ReviewsListProps {
  items: ReviewDto[]
  empty: string | null
  recipe: RecipeDetailDto
  isRecipeAuthor: boolean
  canModerate: boolean
  onChanged: () => void
}

function ReviewsList({ items, empty, recipe, isRecipeAuthor, canModerate, onChanged }: ReviewsListProps) {
  if (items.length === 0) {
    return empty ? <Typography color="text.secondary">{empty}</Typography> : null
  }
  return (
    <Box>
      {items.map((review) => (
        <ReviewCard
          key={review.id}
          review={review}
          recipeAuthor={recipe.author}
          isRecipeAuthor={isRecipeAuthor}
          canModerate={canModerate}
          onChanged={onChanged}
        />
      ))}
    </Box>
  )
}

interface WriteReviewBlockProps {
  recipe: RecipeDetailDto
  canReview: boolean
  isRecipeAuthor: boolean
  hasMyReview: boolean
  onCreated: () => void
}

/** Форма або пояснення, чому її немає: гість, автор рецепта, непідтверджений email. */
function WriteReviewBlock({ recipe, canReview, isRecipeAuthor, hasMyReview, onCreated }: WriteReviewBlockProps) {
  const { user } = useAuth()
  const location = useLocation()
  const notify = useNotify()

  if (recipe.status !== 'Published' || hasMyReview) return null

  if (!user) {
    return (
      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ alignItems: { sm: 'center' }, justifyContent: 'space-between' }}>
          <Typography>Готували за цим рецептом? Поділіться, як вийшло.</Typography>
          <Button variant="contained" component={RouterLink} to={`/login?returnUrl=${encodeURIComponent(`${location.pathname}#reviews`)}`}>
            Увійти, щоб залишити відгук
          </Button>
        </Stack>
      </Paper>
    )
  }

  if (isRecipeAuthor) {
    return <Typography color="text.secondary">Це ваш рецепт: тут з'являтимуться відгуки інших. Ви можете відповісти на них і позначити найкращий.</Typography>
  }

  if (!canReview) return null

  if (!user.emailConfirmed) {
    return <ConfirmEmailNotice email={user.email} text="Підтвердьте email, щоб залишати відгуки." />
  }

  return (
    <Paper variant="outlined" sx={{ p: 2 }}>
      <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>
        Ваш відгук
      </Typography>
      <ReviewForm
        recipeId={recipe.id}
        onSaved={() => {
          notify('Дякуємо за відгук!', { severity: 'success' })
          onCreated()
        }}
      />
    </Paper>
  )
}
