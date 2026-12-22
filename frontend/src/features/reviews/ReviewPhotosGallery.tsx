import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import ButtonBase from '@mui/material/ButtonBase'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { reviewsApi } from '../../api/reviews'
import { DELETED_USER } from '../users/labels'
import { PhotoViewer } from './PhotoViewer'

const PAGE_SIZE = 12

/** «Як це вийшло в інших» — фото з усіх відгуків, новіші першими; «Показати ще» підвантажує більше. */
export function ReviewPhotosGallery({ recipeId, total }: { recipeId: string; total: number }) {
  const [limit, setLimit] = useState(PAGE_SIZE)
  const [viewerIndex, setViewerIndex] = useState<number | null>(null)
  const { data } = useQuery({
    queryKey: ['reviews', recipeId, 'photos', limit],
    queryFn: () => reviewsApi.photos(recipeId, 1, limit),
    placeholderData: keepPreviousData,
  })

  const items = data?.items ?? []
  if (total === 0 || items.length === 0) return null

  return (
    <Stack spacing={1.5} component="section" aria-labelledby="review-photos-title">
      <Typography id="review-photos-title" variant="h6" component="h3">
        Як це вийшло в інших
      </Typography>
      <Box sx={{ display: 'grid', gap: 1, gridTemplateColumns: 'repeat(auto-fill, minmax(96px, 1fr))' }}>
        {items.map((item, index) => (
          <ButtonBase
            key={`${item.reviewId}-${item.photo.id}`}
            onClick={() => setViewerIndex(index)}
            aria-label={`Фото від ${item.author?.displayName ?? DELETED_USER}`}
            sx={{ borderRadius: 1, overflow: 'hidden' }}
          >
            <Box component="img" src={item.photo.url} alt="" loading="lazy" sx={{ display: 'block', width: '100%', aspectRatio: '1', objectFit: 'cover' }} />
          </ButtonBase>
        ))}
      </Box>
      {(data?.totalCount ?? 0) > items.length && (
        <Button onClick={() => setLimit((l) => Math.min(l + PAGE_SIZE, 48))} sx={{ alignSelf: 'flex-start' }} disabled={limit >= 48}>
          Показати ще
        </Button>
      )}
      <PhotoViewer
        photos={items.map((item) => ({ photo: item.photo, caption: `${item.author?.displayName ?? DELETED_USER} · ${'★'.repeat(item.rating)}` }))}
        index={viewerIndex}
        onIndexChange={setViewerIndex}
      />
    </Stack>
  )
}
