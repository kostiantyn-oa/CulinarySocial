import { useState } from 'react'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import type { MediaResponse } from '../../../api/types'
import { ImageUpload } from '../../media/ImageUpload'

export const CAPTION_MAX = 200

export function PhotoDialog({ onClose, onInsert }: { onClose: () => void; onInsert: (photo: MediaResponse, caption: string) => void }) {
  const [photo, setPhoto] = useState<MediaResponse | null>(null)
  const [caption, setCaption] = useState('')

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle>Фото в тексті</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <ImageUpload label="" value={photo} onChange={setPhoto} />
          <TextField
            label="Підпис"
            fullWidth
            value={caption}
            onChange={(e) => setCaption(e.target.value)}
            helperText="Видно під фото; його ж озвучить програма для незрячих"
            slotProps={{ htmlInput: { maxLength: CAPTION_MAX } }}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Скасувати</Button>
        <Button variant="contained" disabled={!photo} onClick={() => photo && onInsert(photo, caption.trim())}>
          Вставити
        </Button>
      </DialogActions>
    </Dialog>
  )
}
