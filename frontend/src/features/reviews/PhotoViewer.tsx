import ChevronLeft from '@mui/icons-material/ChevronLeft'
import ChevronRight from '@mui/icons-material/ChevronRight'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import Box from '@mui/material/Box'
import Dialog from '@mui/material/Dialog'
import IconButton from '@mui/material/IconButton'
import Typography from '@mui/material/Typography'
import type { MediaRef } from '../../api/types'

export interface ViewerPhoto {
  photo: MediaRef
  caption?: string
}

interface PhotoViewerProps {
  photos: ViewerPhoto[]
  index: number | null
  onIndexChange: (index: number | null) => void
}

/** Перегляд фото на весь екран зі стрілками (і клавішами ←/→). */
export function PhotoViewer({ photos, index, onIndexChange }: PhotoViewerProps) {
  const current = index === null ? undefined : photos[index]
  const go = (delta: number) => {
    if (index === null || photos.length < 2) return
    onIndexChange((index + delta + photos.length) % photos.length)
  }

  return (
    <Dialog
      open={Boolean(current)}
      onClose={() => onIndexChange(null)}
      maxWidth="lg"
      onKeyDown={(e) => {
        if (e.key === 'ArrowLeft') go(-1)
        if (e.key === 'ArrowRight') go(1)
      }}
      slotProps={{ paper: { sx: { bgcolor: 'common.black', m: 1 } } }}
    >
      {current && index !== null && (
        <Box sx={{ position: 'relative' }}>
          <Box
            component="img"
            src={current.photo.url}
            alt={current.caption ?? `Фото ${index + 1}`}
            sx={{ display: 'block', maxWidth: '100%', maxHeight: '85vh', mx: 'auto' }}
          />
          <IconButton onClick={() => onIndexChange(null)} aria-label="Закрити" sx={{ position: 'absolute', top: 8, right: 8, color: 'common.white', bgcolor: 'rgba(0,0,0,.4)' }}>
            <CloseOutlined />
          </IconButton>
          {photos.length > 1 && (
            <>
              <IconButton onClick={() => go(-1)} aria-label="Попереднє фото" sx={{ position: 'absolute', top: '50%', left: 8, transform: 'translateY(-50%)', color: 'common.white', bgcolor: 'rgba(0,0,0,.4)' }}>
                <ChevronLeft />
              </IconButton>
              <IconButton onClick={() => go(1)} aria-label="Наступне фото" sx={{ position: 'absolute', top: '50%', right: 8, transform: 'translateY(-50%)', color: 'common.white', bgcolor: 'rgba(0,0,0,.4)' }}>
                <ChevronRight />
              </IconButton>
            </>
          )}
          <Typography variant="body2" sx={{ color: 'common.white', px: 2, py: 1 }}>
            {current.caption ? `${current.caption} · ` : ''}
            {index + 1} з {photos.length}
          </Typography>
        </Box>
      )}
    </Dialog>
  )
}
