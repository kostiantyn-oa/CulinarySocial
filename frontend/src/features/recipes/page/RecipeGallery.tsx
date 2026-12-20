import { useState } from 'react'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Box from '@mui/material/Box'
import ButtonBase from '@mui/material/ButtonBase'
import Stack from '@mui/material/Stack'
import type { MediaRef } from '../../../api/types'

/** Головне фото + мініатюри (обкладинка першою, далі галерея без повторів). */
export function RecipeGallery({ cover, gallery, title }: { cover: MediaRef | null; gallery: MediaRef[]; title: string }) {
  const images = [...(cover ? [cover] : []), ...gallery.filter((g) => g.id !== cover?.id)]
  const [index, setIndex] = useState(0)
  const current = images[Math.min(index, images.length - 1)]

  if (!current) {
    return (
      <Box sx={{ aspectRatio: '4 / 3', display: 'grid', placeItems: 'center', bgcolor: 'action.hover', color: 'text.disabled', borderRadius: 1 }}>
        <RestaurantOutlined sx={{ fontSize: 64 }} />
      </Box>
    )
  }

  return (
    <Stack spacing={1}>
      <Box
        component="img"
        src={current.url}
        alt={images.length > 1 ? `${title} — фото ${index + 1} з ${images.length}` : title}
        width={current.width}
        height={current.height}
        sx={{ display: 'block', width: '100%', height: 'auto', aspectRatio: '4 / 3', objectFit: 'cover', borderRadius: 1, bgcolor: 'action.hover' }}
      />
      {images.length > 1 && (
        <Stack direction="row" spacing={1} sx={{ overflowX: 'auto', pb: 0.5, displayPrint: 'none' }}>
          {images.map((image, i) => (
            <ButtonBase
              key={image.id}
              onClick={() => setIndex(i)}
              aria-label={`Показати фото ${i + 1}`}
              aria-current={i === index}
              sx={{ flexShrink: 0, borderRadius: 1, overflow: 'hidden', outline: 2, outlineColor: i === index ? 'primary.main' : 'transparent', outlineOffset: -2 }}
            >
              <Box component="img" src={image.url} alt="" loading="lazy" sx={{ display: 'block', width: 72, height: 54, objectFit: 'cover' }} />
            </ButtonBase>
          ))}
        </Stack>
      )}
    </Stack>
  )
}
