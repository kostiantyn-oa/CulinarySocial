import { useRef, useState, type FormEvent } from 'react'
import AddPhotoAlternateOutlined from '@mui/icons-material/AddPhotoAlternateOutlined'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import FormHelperText from '@mui/material/FormHelperText'
import IconButton from '@mui/material/IconButton'
import MenuItem from '@mui/material/MenuItem'
import LinearProgress from '@mui/material/LinearProgress'
import Rating from '@mui/material/Rating'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { adaptationsApi } from '../../api/adaptations'
import { mediaApi } from '../../api/media'
import { getErrorMessage, getProblem } from '../../api/problem'
import { reviewsApi } from '../../api/reviews'
import type { MediaRef, ReviewDto } from '../../api/types'
import { plural } from '../../lib/plural'
import { adaptationKeys } from '../adaptations/adaptationKeys'
import { IMAGE_ACCEPT, validateImage } from '../media/imageRules'
import { MAX_REVIEW_PHOTOS, RATING_HINTS, REVIEW_TEXT_MAX } from './reviewLabels'

interface ReviewFormProps {
  recipeId: string
  /** Є — редагування власного відгуку */
  review?: ReviewDto
  onSaved: (review: ReviewDto) => void
  onCancel?: () => void
}

type FieldErrors = Partial<Record<'rating' | 'text' | 'photoIds' | 'adaptationId', string>>

/** Відгук = оцінка + текст + до 5 фото (необов'язкові) + «Моя версія», якщо готували за нею. */
export function ReviewForm({ recipeId, review, onSaved, onCancel }: ReviewFormProps) {
  const [rating, setRating] = useState<number | null>(review?.rating ?? null)
  const [hover, setHover] = useState(-1)
  const [text, setText] = useState(review?.text ?? '')
  const [photos, setPhotos] = useState<MediaRef[]>(review?.photos ?? [])
  const [adaptationId, setAdaptationId] = useState(review?.adaptationId ?? '')
  const versions = useQuery({ queryKey: adaptationKeys.mine(recipeId), queryFn: () => adaptationsApi.mine(recipeId) }).data ?? []
  const [uploading, setUploading] = useState<{ done: number; total: number } | null>(null)
  const [uploadErrors, setUploadErrors] = useState<string[]>([])
  const [errors, setErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)

  const left = MAX_REVIEW_PHOTOS - photos.length

  const upload = async (files: File[]) => {
    const problems: string[] = []
    const valid = files.filter((file) => {
      const invalid = validateImage(file)
      if (invalid) problems.push(invalid)
      return !invalid
    })
    if (valid.length > left) problems.push(`До відгуку — не більше ${MAX_REVIEW_PHOTOS} фото; додано перші ${left}.`)
    const queue = valid.slice(0, Math.max(left, 0))

    setUploading({ done: 0, total: queue.length })
    for (const [index, file] of queue.entries()) {
      try {
        const media = await mediaApi.upload(file)
        setPhotos((current) => [...current, { id: media.id, url: media.url, width: media.width, height: media.height }])
      } catch (e) {
        problems.push(`«${file.name}»: ${getProblem(e)?.errors?.file?.[0] ?? getErrorMessage(e)}`)
      }
      setUploading({ done: index + 1, total: queue.length })
    }
    setUploading(null)
    setUploadErrors(problems)
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const local: FieldErrors = {}
    if (!rating) local.rating = 'Оцініть рецепт від 1 до 5 зірок.'
    if (!text.trim()) local.text = 'Напишіть кілька слів про те, як вийшло.'
    setErrors(local)
    setFormError(null)
    if (Object.keys(local).length > 0 || !rating) return

    setSaving(true)
    try {
      const body = { rating, text: text.trim(), photoIds: photos.map((p) => p.id), adaptationId: adaptationId || null }
      const saved = review ? await reviewsApi.update(review.id, body) : await reviewsApi.create(recipeId, body)
      onSaved(saved)
    } catch (e) {
      const fieldErrors = getProblem(e)?.errors
      const mapped: FieldErrors = {
        rating: fieldErrors?.rating?.[0],
        text: fieldErrors?.text?.[0],
        photoIds: fieldErrors?.photoIds?.[0],
        adaptationId: fieldErrors?.adaptationId?.[0],
      }
      setErrors(mapped)
      if (Object.values(mapped).every((m) => !m)) setFormError(getErrorMessage(e))
    } finally {
      setSaving(false)
    }
  }

  const hint = RATING_HINTS[hover !== -1 ? hover : (rating ?? 0)]

  return (
    <Stack component="form" spacing={2} onSubmit={(e) => void submit(e)} noValidate>
      <div>
        <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center' }}>
          <Rating
            name="review-rating"
            value={rating}
            size="large"
            getLabelText={(value: number) => `${value} ${plural(value, ['зірка', 'зірки', 'зірок'])}`}
            emptyLabelText="Без оцінки"
            onChange={(_, value) => {
              setRating(value)
              setErrors((current) => ({ ...current, rating: undefined }))
            }}
            onChangeActive={(_, value) => setHover(value)}
          />
          {hint && <Typography color="textSecondary">{hint}</Typography>}
        </Stack>
        {errors.rating && <FormHelperText error>{errors.rating}</FormHelperText>}
      </div>

      <TextField
        label="Як вийшло?"
        placeholder="Що вдалося, що змінили б, поради іншим"
        multiline
        minRows={3}
        value={text}
        onChange={(e) => {
          setText(e.target.value)
          setErrors((current) => ({ ...current, text: undefined }))
        }}
        error={Boolean(errors.text)}
        helperText={errors.text ?? `${text.length} / ${REVIEW_TEXT_MAX}`}
        slotProps={{ htmlInput: { maxLength: REVIEW_TEXT_MAX } }}
      />

      {versions.length > 0 && (
        <TextField
          select
          label="За чим готували"
          value={versions.some((v) => v.id === adaptationId) ? adaptationId : ''}
          onChange={(e) => {
            setAdaptationId(e.target.value)
            setErrors((current) => ({ ...current, adaptationId: undefined }))
          }}
          error={Boolean(errors.adaptationId)}
          helperText={errors.adaptationId ?? (adaptationId ? 'Назву версії побачать усі: «Адаптовано: …». Сама версія лишиться приватною.' : undefined)}
          slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
        >
          <MenuItem value="">За оригінальним рецептом</MenuItem>
          {versions.map((v) => (
            <MenuItem key={v.id} value={v.id}>
              Моя версія: {v.title}
            </MenuItem>
          ))}
        </TextField>
      )}

      {photos.length > 0 && (
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {photos.map((photo, index) => (
            <Box key={photo.id} sx={{ position: 'relative' }}>
              <Box component="img" src={photo.url} alt={`Фото ${index + 1}`} sx={{ display: 'block', width: 88, height: 88, objectFit: 'cover', borderRadius: 1 }} />
              <IconButton
                size="small"
                aria-label={`Прибрати фото ${index + 1}`}
                onClick={() => setPhotos((current) => current.filter((p) => p.id !== photo.id))}
                sx={{ position: 'absolute', top: 2, right: 2, bgcolor: 'background.paper', '&:hover': { bgcolor: 'background.paper' } }}
              >
                <CloseOutlined fontSize="small" />
              </IconButton>
            </Box>
          ))}
        </Stack>
      )}
      {uploading && <LinearProgress variant="determinate" value={uploading.total === 0 ? 100 : (uploading.done / uploading.total) * 100} />}
      {uploadErrors.length > 0 && (
        <Alert severity="warning" onClose={() => setUploadErrors([])}>
          {uploadErrors.map((e) => (
            <div key={e}>{e}</div>
          ))}
        </Alert>
      )}
      {errors.photoIds && <FormHelperText error>{errors.photoIds}</FormHelperText>}
      {formError && <Alert severity="error">{formError}</Alert>}

      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
        <Button type="submit" variant="contained" disabled={saving || uploading !== null}>
          {review ? 'Зберегти' : 'Опублікувати відгук'}
        </Button>
        <Button
          startIcon={<AddPhotoAlternateOutlined />}
          onClick={() => inputRef.current?.click()}
          disabled={left <= 0 || uploading !== null || saving}
        >
          Додати фото{photos.length > 0 ? ` (ще ${Math.max(left, 0)})` : ''}
        </Button>
        {onCancel && (
          <Button onClick={onCancel} disabled={saving}>
            Скасувати
          </Button>
        )}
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
      </Stack>
    </Stack>
  )
}
