import { useState, type FormEvent } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import EditNoteOutlined from '@mui/icons-material/EditNoteOutlined'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import { assistantApi } from '../../api/assistant'
import { AssistantError } from './AssistantError'
import { AssistantQuota } from './AssistantQuota'
import { RecognizedProducts } from './RecognizedProducts'
import { useAssistantRequest } from './useAssistantRequest'

/** «Написати текстом»: перелік через кому розбере код, живу мову — ШІ. */
export function TextProducts({ onAdd }: { onAdd: (ids: string[]) => void }) {
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const request = useAssistantRequest(assistantApi.parseIngredients)

  if (!open) {
    return (
      <Button startIcon={<EditNoteOutlined />} onClick={() => setOpen(true)} sx={{ alignSelf: 'flex-start' }}>
        Написати текстом
      </Button>
    )
  }

  return (
    <Stack spacing={1.5}>
      <Stack
        component="form"
        spacing={1}
        noValidate
        onSubmit={(e: FormEvent) => {
          e.preventDefault()
          if (text.trim()) request.mutate(text.trim())
        }}
      >
        <TextField
          label="Що є вдома"
          placeholder="Пів пачки масла, кілька яєць, трохи гречки"
          multiline
          minRows={2}
          autoFocus
          value={text}
          onChange={(e) => {
            setText(e.target.value)
            request.reset()
          }}
          slotProps={{ htmlInput: { maxLength: 500 } }}
        />
        <Stack direction="row" spacing={1}>
          <Button type="submit" variant="outlined" startIcon={<AutoAwesomeOutlined />} loading={request.isPending} loadingPosition="start" disabled={!text.trim()}>
            Розпізнати
          </Button>
          <Button onClick={() => setOpen(false)}>Закрити</Button>
        </Stack>
        <AssistantQuota />
      </Stack>
      {request.isError && <AssistantError error={request.error} />}
      {request.data && (
        <RecognizedProducts
          key={request.data.meta?.requestId ?? text}
          result={request.data}
          confirmLabel="Додати до списку"
          onConfirm={(ids) => {
            onAdd(ids)
            setText('')
            request.reset()
            setOpen(false)
          }}
        />
      )}
    </Stack>
  )
}
