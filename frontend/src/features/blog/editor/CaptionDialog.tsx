import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import TextField from '@mui/material/TextField'
import { CAPTION_MAX } from './PhotoDialog'

export function CaptionDialog({ initial, onClose, onSave }: { initial: string; onClose: () => void; onSave: (caption: string) => void }) {
  const [text, setText] = useState(initial)
  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <Box
        component="form"
        sx={{ display: 'contents' }}
        onSubmit={(e) => {
          e.preventDefault()
          e.stopPropagation() // редактор поста — теж форма
          onSave(text.trim())
        }}
      >
        <DialogTitle>Підпис до фото</DialogTitle>
        <DialogContent>
          <TextField autoFocus fullWidth label="Підпис" value={text} onChange={(e) => setText(e.target.value)} sx={{ mt: 1 }} slotProps={{ htmlInput: { maxLength: CAPTION_MAX } }} />
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Скасувати</Button>
          <Button type="submit" variant="contained">
            Зберегти
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
