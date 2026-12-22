import { useEffect, useRef, useState } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import PhotoCameraOutlined from '@mui/icons-material/PhotoCameraOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useNavigate } from 'react-router-dom'
import { assistantApi } from '../../api/assistant'
import { getProblem } from '../../api/problem'
import { IMAGE_ACCEPT, validateImage } from '../media/imageRules'
import { AssistantError } from './AssistantError'
import { AssistantQuota } from './AssistantQuota'
import { RecognizedProducts } from './RecognizedProducts'
import { leftoversUrl } from './leftoversUrl'
import { useAssistantRequest } from './useAssistantRequest'

/** Пошук за фото холодильника: ШІ розпізнає продукти, людина підтверджує, шукає — звичайний пошук за залишками. */
export function PhotoSearch() {
  const navigate = useNavigate()
  const inputRef = useRef<HTMLInputElement>(null)
  const [photo, setPhoto] = useState<{ file: File; url: string } | null>(null)
  const [invalid, setInvalid] = useState<string | null>(null)
  const request = useAssistantRequest(assistantApi.recognizePhoto)

  useEffect(() => () => void (photo && URL.revokeObjectURL(photo.url)), [photo])

  const choose = (file: File) => {
    request.reset()
    const problem = validateImage(file)
    setInvalid(problem)
    setPhoto(problem ? null : { file, url: URL.createObjectURL(file) })
  }

  const fileError = getProblem(request.error)?.errors?.file?.[0]

  return (
    <Stack spacing={2.5} sx={{ maxWidth: 640 }}>
      <Typography color="textSecondary">Сфотографуйте полицю холодильника — помічник назве продукти, а ви підтвердите список.</Typography>
      <Alert severity="warning">
        Фото обробляє зовнішній сервіс штучного інтелекту. Переконайтеся, що на ньому немає людей, документів та інших особистих речей. На нашому сайті фото не
        зберігається.
      </Alert>
      <AssistantQuota />

      {photo && <Box component="img" src={photo.url} alt="Вибране фото" sx={{ display: 'block', maxWidth: '100%', maxHeight: 320, objectFit: 'contain', alignSelf: 'flex-start', borderRadius: 1 }} />}
      {invalid && <Alert severity="error">{invalid}</Alert>}

      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
        <Button variant={photo ? 'outlined' : 'contained'} startIcon={<PhotoCameraOutlined />} onClick={() => inputRef.current?.click()} disabled={request.isPending}>
          {photo ? 'Інше фото' : 'Обрати фото'}
        </Button>
        {photo && (
          <Button variant="contained" startIcon={<AutoAwesomeOutlined />} loading={request.isPending} loadingPosition="start" onClick={() => request.mutate(photo.file)}>
            {request.isPending ? 'Розпізнаємо…' : 'Розпізнати продукти'}
          </Button>
        )}
        <input
          ref={inputRef}
          type="file"
          accept={IMAGE_ACCEPT.join(',')}
          hidden
          aria-label="Фото холодильника"
          onChange={(e) => {
            const file = e.target.files?.[0]
            e.target.value = ''
            if (file) choose(file)
          }}
        />
      </Stack>

      {request.isError && (fileError ? <Alert severity="error">{fileError}</Alert> : <AssistantError error={request.error} />)}
      {request.data && (
        <RecognizedProducts
          key={request.data.meta?.requestId}
          result={request.data}
          confirmLabel="Шукати рецепти"
          onConfirm={(ids) => navigate(leftoversUrl(ids))}
        />
      )}
    </Stack>
  )
}
