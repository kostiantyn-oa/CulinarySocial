import { useState } from 'react'
import Box from '@mui/material/Box'
import ButtonBase from '@mui/material/ButtonBase'
import Chip from '@mui/material/Chip'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { ModeratedItemDto } from '../../api/types'
import { PhotoViewer } from '../reviews/PhotoViewer'
import { UserName } from '../users/UserLabel'
import { itemLink, TARGET_LABELS } from './moderationLabels'

/** Сам об'єкт скарги: тип, стан, автор, текст і посилання — щоб вирішити, не виходячи з черги. */
export function ModeratedItemView({ item }: { item: ModeratedItemDto }) {
  const [viewerIndex, setViewerIndex] = useState<number | null>(null)
  const link = itemLink(item)
  const isReply = item.type === 'Comment' || item.type === 'Review'

  return (
    <Stack spacing={1}>
      <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
        <Chip size="small" label={TARGET_LABELS[item.type]} />
        {item.isHidden && !item.isDeleted && <Chip size="small" color="warning" label="Приховано" />}
        {item.isDeleted && <Chip size="small" variant="outlined" label={item.type === 'User' ? 'Акаунт видалено' : 'Видалено'} />}
        {item.type !== 'User' && <UserName user={item.author} />}
      </Stack>

      {!isReply && (
        <Typography variant="h6" component="h3" sx={{ overflowWrap: 'anywhere' }}>
          {link ? (
            <Link component={RouterLink} to={link} color="inherit" target="_blank" rel="noopener">
              {item.label}
            </Link>
          ) : (
            item.label
          )}
        </Typography>
      )}
      {item.text && <Typography sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{item.text}</Typography>}
      {item.photos.length > 0 && (
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {item.photos.map((photo, index) => (
            <ButtonBase key={photo.id} onClick={() => setViewerIndex(index)} aria-label={`Відкрити фото ${index + 1}`} sx={{ borderRadius: 1, overflow: 'hidden' }}>
              <Box component="img" src={photo.url} alt="" loading="lazy" sx={{ display: 'block', width: 96, height: 96, objectFit: 'cover' }} />
            </ButtonBase>
          ))}
        </Stack>
      )}
      {isReply && item.link && (
        <Typography variant="body2" color="textSecondary" sx={{ overflowWrap: 'anywhere' }}>
          До{' '}
          {link ? (
            <Link component={RouterLink} to={link} target="_blank" rel="noopener">
              «{item.link.title}»
            </Link>
          ) : (
            `«${item.link.title}»`
          )}
        </Typography>
      )}
      <PhotoViewer photos={item.photos.map((photo) => ({ photo, caption: item.author?.displayName ?? '' }))} index={viewerIndex} onIndexChange={setViewerIndex} />
    </Stack>
  )
}
