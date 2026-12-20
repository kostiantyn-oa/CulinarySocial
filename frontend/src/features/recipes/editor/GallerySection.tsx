import { useRef, useState } from 'react'
import AddPhotoAlternateOutlined from '@mui/icons-material/AddPhotoAlternateOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import StarOutlined from '@mui/icons-material/StarOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import LinearProgress from '@mui/material/LinearProgress'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import { useFieldArray, useFormContext } from 'react-hook-form'
import { mediaApi } from '../../../api/media'
import { getErrorMessage, getProblem } from '../../../api/problem'
import type { MediaRef } from '../../../api/types'
import { DragHandle } from '../../../components/sortable/DragHandle'
import { SortableList } from '../../../components/sortable/SortableList'
import { useSortableItem } from '../../../components/sortable/useSortableItem'
import { IMAGE_ACCEPT, validateImage } from '../../media/imageRules'
import type { RecipeFormValues } from './formModel'
import { SectionCard } from './SectionCard'

const MAX_GALLERY = 10

/** Галерея: кілька фото за раз, порядок — перетягуванням, будь-яке можна зробити обкладинкою. */
export function GallerySection() {
  const { control, setValue, watch } = useFormContext<RecipeFormValues>()
  const gallery = useFieldArray({ control, name: 'gallery', keyName: 'fieldId' })
  const cover = watch('cover')
  const inputRef = useRef<HTMLInputElement>(null)
  const [uploading, setUploading] = useState<{ done: number; total: number } | null>(null)
  const [errors, setErrors] = useState<string[]>([])

  const left = MAX_GALLERY - gallery.fields.length

  const upload = async (files: File[]) => {
    const problems: string[] = []
    const valid = files.filter((file) => {
      const invalid = validateImage(file)
      if (invalid) problems.push(invalid)
      return !invalid
    })
    if (valid.length > left) problems.push(`У галереї — не більше ${MAX_GALLERY} фото; додано перші ${left}.`)
    const queue = valid.slice(0, Math.max(left, 0))

    // по одному: так видно прогрес, і не впираємося в ліміт запитів
    setUploading({ done: 0, total: queue.length })
    for (const [index, file] of queue.entries()) {
      try {
        const media = await mediaApi.upload(file)
        gallery.append({ id: media.id, url: media.url, width: media.width, height: media.height })
      } catch (e) {
        problems.push(`«${file.name}»: ${getProblem(e)?.errors?.file?.[0] ?? getErrorMessage(e)}`)
      }
      setUploading({ done: index + 1, total: queue.length })
    }
    setUploading(null)
    setErrors(problems)
  }

  return (
    <SectionCard title="Галерея" hint={`До ${MAX_GALLERY} фото. Перетягніть, щоб змінити порядок; ★ — зробити обкладинкою.`}>
      {gallery.fields.length > 0 && (
        <SortableList ids={gallery.fields.map((f) => f.fieldId)} onMove={gallery.move} layout="grid">
          <Box sx={{ display: 'grid', gap: 1.5, gridTemplateColumns: 'repeat(auto-fill, minmax(140px, 1fr))' }}>
            {gallery.fields.map((photo, index) => (
              <GalleryItem
                key={photo.fieldId}
                sortableId={photo.fieldId}
                photo={photo}
                index={index}
                isCover={cover?.id === photo.id}
                onMakeCover={() => setValue('cover', { id: photo.id, url: photo.url, width: photo.width, height: photo.height }, { shouldDirty: true })}
                onRemove={() => gallery.remove(index)}
              />
            ))}
          </Box>
        </SortableList>
      )}

      {uploading && (
        <LinearProgress variant="determinate" value={uploading.total === 0 ? 100 : (uploading.done / uploading.total) * 100} />
      )}
      {errors.length > 0 && (
        <Alert severity="warning" onClose={() => setErrors([])}>
          {errors.map((e) => (
            <div key={e}>{e}</div>
          ))}
        </Alert>
      )}

      <Box>
        <Button
          startIcon={<AddPhotoAlternateOutlined />}
          onClick={() => inputRef.current?.click()}
          disabled={left <= 0 || uploading !== null}
        >
          Додати фото{left < MAX_GALLERY ? ` (ще ${Math.max(left, 0)})` : ''}
        </Button>
        <input
          ref={inputRef}
          type="file"
          accept={IMAGE_ACCEPT.join(',')}
          multiple
          hidden
          onChange={(e) => {
            const files = Array.from(e.target.files ?? [])
            e.target.value = ''
            if (files.length > 0) void upload(files)
          }}
        />
      </Box>
    </SectionCard>
  )
}

interface GalleryItemProps {
  sortableId: string
  photo: MediaRef
  index: number
  isCover: boolean
  onMakeCover: () => void
  onRemove: () => void
}

function GalleryItem({ sortableId, photo, index, isCover, onMakeCover, onRemove }: GalleryItemProps) {
  const { setNodeRef, style, handleProps } = useSortableItem(sortableId)

  return (
    <Box ref={setNodeRef} style={style} sx={{ border: 1, borderColor: isCover ? 'primary.main' : 'divider', borderRadius: 1, overflow: 'hidden', bgcolor: 'background.paper' }}>
      <Box component="img" src={photo.url} alt={`Фото ${index + 1}`} sx={{ display: 'block', width: '100%', aspectRatio: '4 / 3', objectFit: 'cover' }} />
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center', px: 0.5 }}>
        <DragHandle {...handleProps} label={`Перемістити фото ${index + 1}`} />
        <Stack direction="row">
          <Tooltip title={isCover ? 'Це обкладинка' : 'Зробити обкладинкою'}>
            <span>
              <IconButton size="small" onClick={onMakeCover} disabled={isCover} aria-label="Зробити обкладинкою" color={isCover ? 'primary' : 'default'}>
                <StarOutlined fontSize="small" />
              </IconButton>
            </span>
          </Tooltip>
          <Tooltip title="Прибрати з галереї">
            <IconButton size="small" onClick={onRemove} aria-label={`Прибрати фото ${index + 1}`}>
              <DeleteOutlined fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>
      </Stack>
    </Box>
  )
}
