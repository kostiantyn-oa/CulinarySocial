import { useRef, useState, type FormEvent } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import AddPhotoAlternateOutlined from '@mui/icons-material/AddPhotoAlternateOutlined'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { verificationApi } from '../../api/chefs'
import { mediaApi } from '../../api/media'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { MediaRef, VerificationRequestDto } from '../../api/types'
import { IMAGE_ACCEPT, validateImage } from '../media/imageRules'

const TEXT_MIN = 50
const TEXT_MAX = 2000
const MAX_LINKS = 5
const MAX_PHOTOS = 5

/** Заявка: розповідь про досвід, посилання, необов'язкові фото дипломів. */
export function VerificationForm({ onSubmitted }: { onSubmitted: (request: VerificationRequestDto) => void }) {
  const [text, setText] = useState('')
  const [links, setLinks] = useState<string[]>([''])
  const [photos, setPhotos] = useState<MediaRef[]>([])
  const [uploading, setUploading] = useState(false)
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)

  const upload = async (files: File[]) => {
    setUploading(true)
    setFormError(null)
    for (const file of files.slice(0, MAX_PHOTOS - photos.length)) {
      const invalid = validateImage(file)
      if (invalid) {
        setFormError(invalid)
        continue
      }
      try {
        const media = await mediaApi.upload(file)
        setPhotos((list) => [...list, { id: media.id, url: media.url, width: media.width, height: media.height }])
      } catch (e) {
        setFormError(getProblem(e)?.errors?.file?.[0] ?? getErrorMessage(e))
      }
    }
    setUploading(false)
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setFormError(null)
    if (text.trim().length < TEXT_MIN) {
      setErrors({ text: [`Розкажіть докладніше: щонайменше ${TEXT_MIN} символів.`] })
      return
    }
    setErrors({})
    setSaving(true)
    try {
      onSubmitted(await verificationApi.submit({ text: text.trim(), links, photoIds: photos.map((p) => p.id) }))
    } catch (e) {
      const fields = getProblem(e)?.errors
      if (fields) setErrors(fields)
      if (!fields || fields.photoIds) setFormError(fields?.photoIds?.[0] ?? getErrorMessage(e))
      setSaving(false)
    }
  }

  return (
    <Stack component="form" spacing={3} noValidate onSubmit={(e) => void submit(e)}>
      <TextField
        label="Розкажіть про свій досвід"
        placeholder="Де навчалися й працювали, які страви ваші найкращі, чому хочете ділитися рецептами"
        required
        multiline
        minRows={6}
        value={text}
        onChange={(e) => {
          setText(e.target.value)
          setErrors((current) => ({ ...current, text: [] }))
        }}
        error={Boolean(errors.text?.[0])}
        helperText={errors.text?.[0] ?? `${text.trim().length} / ${TEXT_MAX}, щонайменше ${TEXT_MIN}`}
        slotProps={{ htmlInput: { maxLength: TEXT_MAX } }}
      />

      <Stack spacing={1.5}>
        <Typography variant="subtitle2">Посилання (необов'язково): сайт ресторану, публікації, соцмережі</Typography>
        {links.map((link, index) => (
          <Stack key={index} direction="row" spacing={1} sx={{ alignItems: 'flex-start' }}>
            <TextField
              fullWidth
              size="small"
              type="url"
              placeholder="https://"
              value={link}
              onChange={(e) => setLinks((list) => list.map((l, i) => (i === index ? e.target.value : l)))}
              error={Boolean(errors[`links[${index}]`])}
              helperText={errors[`links[${index}]`]?.[0]}
              slotProps={{ htmlInput: { 'aria-label': `Посилання ${index + 1}`, maxLength: 300 } }}
            />
            {links.length > 1 && (
              <IconButton aria-label={`Прибрати посилання ${index + 1}`} onClick={() => setLinks((list) => list.filter((_, i) => i !== index))}>
                <CloseOutlined />
              </IconButton>
            )}
          </Stack>
        ))}
        {links.length < MAX_LINKS && (
          <Button size="small" startIcon={<AddOutlined />} onClick={() => setLinks((list) => [...list, ''])} sx={{ alignSelf: 'flex-start' }}>
            Ще посилання
          </Button>
        )}
      </Stack>

      <Stack spacing={1.5}>
        <Typography variant="subtitle2">Фото дипломів чи сертифікатів (необов'язково, до {MAX_PHOTOS})</Typography>
        <Typography variant="body2" color="textSecondary">
          На сайті їх бачать лише модератори. Через 30 днів після рішення фото видаляються.
        </Typography>
        {photos.length > 0 && (
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {photos.map((photo, index) => (
              <Box key={photo.id} sx={{ position: 'relative' }}>
                <Box component="img" src={photo.url} alt={`Фото ${index + 1}`} sx={{ display: 'block', width: 112, height: 112, objectFit: 'cover', borderRadius: 1 }} />
                <IconButton
                  size="small"
                  aria-label={`Прибрати фото ${index + 1}`}
                  onClick={() => setPhotos((list) => list.filter((p) => p.id !== photo.id))}
                  sx={{ position: 'absolute', top: 2, right: 2, bgcolor: 'background.paper', '&:hover': { bgcolor: 'background.paper' } }}
                >
                  <CloseOutlined fontSize="small" />
                </IconButton>
              </Box>
            ))}
          </Stack>
        )}
        <Button
          startIcon={<AddPhotoAlternateOutlined />}
          onClick={() => inputRef.current?.click()}
          loading={uploading}
          loadingPosition="start"
          disabled={photos.length >= MAX_PHOTOS}
          sx={{ alignSelf: 'flex-start' }}
        >
          Додати фото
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
      </Stack>

      {formError && <Alert severity="error">{formError}</Alert>}
      <Button type="submit" variant="contained" disabled={saving || uploading} sx={{ alignSelf: 'flex-start' }}>
        Надіслати заявку
      </Button>
    </Stack>
  )
}
