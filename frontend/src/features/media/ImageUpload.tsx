import { useRef, useState, type DragEvent } from 'react'
import AddPhotoAlternateOutlined from '@mui/icons-material/AddPhotoAlternateOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import IconButton from '@mui/material/IconButton'
import LinearProgress from '@mui/material/LinearProgress'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { mediaApi } from '../../api/media'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { MediaResponse } from '../../api/types'

const MAX_BYTES = 10 * 1024 * 1024
const ACCEPT = ['image/jpeg', 'image/png', 'image/webp']

interface ImageUploadProps {
  value: MediaResponse | null
  onChange: (value: MediaResponse | null) => void
  label?: string
}

/**
 * Завантаження одного зображення: клік або перетягування, прогрес, попередній перегляд, видалення.
 * Перевірка типу й розміру в браузері — лише для зручності; справжня перевірка за вмістом — на сервері.
 */
export function ImageUpload({ value, onChange, label = 'Фото' }: ImageUploadProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [progress, setProgress] = useState<number | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [dragOver, setDragOver] = useState(false)

  const upload = async (file: File) => {
    setError(null)
    if (!ACCEPT.includes(file.type)) {
      setError('Оберіть зображення JPEG, PNG або WebP.')
      return
    }
    if (file.size > MAX_BYTES) {
      setError('Файл більший за 10 МБ.')
      return
    }

    setProgress(0)
    try {
      onChange(await mediaApi.upload(file, setProgress))
    } catch (e) {
      setError(getProblem(e)?.errors?.file?.[0] ?? getErrorMessage(e))
    } finally {
      setProgress(null)
    }
  }

  const remove = async () => {
    if (!value) return
    setError(null)
    try {
      await mediaApi.remove(value.id)
      onChange(null)
    } catch (e) {
      setError(getErrorMessage(e))
    }
  }

  const onDrop = (event: DragEvent) => {
    event.preventDefault()
    setDragOver(false)
    const file = event.dataTransfer.files[0]
    if (file) void upload(file)
  }

  return (
    <Stack spacing={1}>
      <Typography variant="subtitle2">{label}</Typography>

      {value ? (
        <Box sx={{ position: 'relative', width: '100%', maxWidth: 360 }}>
          {/* width/height від сервера: місце під фото зарезервоване ще до завантаження */}
          <Box
            component="img"
            src={value.url}
            alt=""
            width={value.width}
            height={value.height}
            sx={{ display: 'block', width: '100%', height: 'auto', borderRadius: 1, border: 1, borderColor: 'divider' }}
          />
          <Tooltip title="Видалити фото">
            <IconButton
              onClick={remove}
              aria-label="Видалити фото"
              size="small"
              sx={{ position: 'absolute', top: 8, right: 8, bgcolor: 'background.paper', '&:hover': { bgcolor: 'background.paper' } }}
            >
              <DeleteOutlined fontSize="small" />
            </IconButton>
          </Tooltip>
          <Typography variant="caption" color="text.secondary">
            {value.width}×{value.height} px · {(value.size / 1024).toFixed(0)} КБ · WebP
          </Typography>
        </Box>
      ) : (
        <Box
          role="button"
          tabIndex={0}
          aria-label="Обрати фото"
          onClick={() => inputRef.current?.click()}
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') inputRef.current?.click()
          }}
          onDragOver={(e) => {
            e.preventDefault()
            setDragOver(true)
          }}
          onDragLeave={() => setDragOver(false)}
          onDrop={onDrop}
          sx={{
            maxWidth: 360,
            p: 3,
            border: 1,
            borderStyle: 'dashed',
            borderColor: dragOver ? 'primary.main' : 'divider',
            borderRadius: 1,
            textAlign: 'center',
            cursor: progress === null ? 'pointer' : 'default',
            color: 'text.secondary',
          }}
        >
          <AddPhotoAlternateOutlined />
          <Typography variant="body2">Натисніть або перетягніть фото сюди</Typography>
          <Typography variant="caption">JPEG, PNG, WebP · до 10 МБ</Typography>
          {progress !== null && <LinearProgress variant="determinate" value={progress} sx={{ mt: 2 }} />}
        </Box>
      )}

      <input
        ref={inputRef}
        type="file"
        accept={ACCEPT.join(',')}
        hidden
        onChange={(e) => {
          const file = e.target.files?.[0]
          e.target.value = '' // той самий файл можна обрати ще раз
          if (file) void upload(file)
        }}
      />

      {error && <Alert severity="error">{error}</Alert>}
    </Stack>
  )
}
