import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import TextField from '@mui/material/TextField'
import { youTubeId } from '../embeds'

export function VideoDialog({ onClose, onInsert }: { onClose: () => void; onInsert: (videoId: string) => void }) {
  const [url, setUrl] = useState('')
  const [error, setError] = useState<string | null>(null)

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <Box
        component="form"
        noValidate
        sx={{ display: 'contents' }}
        onSubmit={(e) => {
          e.preventDefault()
          e.stopPropagation() // редактор поста — теж форма
          const id = youTubeId(url)
          if (id) onInsert(id)
          else setError('Це не схоже на посилання на відео YouTube.')
        }}
      >
        <DialogTitle>Відео з YouTube</DialogTitle>
        <DialogContent>
          <TextField
            autoFocus
            fullWidth
            label="Посилання на відео"
            placeholder="https://youtu.be/…"
            value={url}
            onChange={(e) => {
              setUrl(e.target.value)
              setError(null)
            }}
            error={error !== null}
            helperText={error}
            sx={{ mt: 1 }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Скасувати</Button>
          <Button type="submit" variant="contained" disabled={!url.trim()}>
            Вставити
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
