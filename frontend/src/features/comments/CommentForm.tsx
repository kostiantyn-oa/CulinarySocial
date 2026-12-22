import { useState, type FocusEvent, type FormEvent } from 'react'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import { getErrorMessage, getProblem } from '../../api/problem'

const TEXT_MAX = 1000

interface CommentFormProps {
  label: string
  submitLabel: string
  initial?: string
  /** «@ім'я » на початку відповіді; без власного тексту надіслати не можна */
  mention?: string
  autoFocus?: boolean
  /** Кидає помилку — форма покаже її й збереже введений текст */
  onSubmit: (text: string) => Promise<void>
  onCancel?: () => void
}

/** Одна форма на три випадки: новий коментар, відповідь, редагування. */
export function CommentForm({ label, submitLabel, initial = '', mention = '', autoFocus = false, onSubmit, onCancel }: CommentFormProps) {
  const [text, setText] = useState(initial || mention)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!text.trim() || text.trim() === mention.trim()) {
      setError('Напишіть коментар.')
      return
    }
    setBusy(true)
    setError(null)
    try {
      await onSubmit(text.trim())
      setText('')
    } catch (e) {
      setError(getProblem(e)?.errors?.text?.[0] ?? getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Stack component="form" spacing={1} onSubmit={(e) => void submit(e)} noValidate>
      <TextField
        label={label}
        multiline
        minRows={2}
        value={text}
        autoFocus={autoFocus}
        onChange={(e) => {
          setText(e.target.value)
          setError(null)
        }}
        error={Boolean(error)}
        helperText={error ?? `${text.length} / ${TEXT_MAX}`}
        slotProps={{
          htmlInput: {
            maxLength: TEXT_MAX,
            // курсор — у кінець, після «@ім'я»
            onFocus: (e: FocusEvent<HTMLTextAreaElement>) => {
              const end = e.target.value.length
              e.target.setSelectionRange(end, end)
            },
          },
        }}
      />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" size="small" disabled={busy}>
          {submitLabel}
        </Button>
        {onCancel && (
          <Button size="small" onClick={onCancel} disabled={busy}>
            Скасувати
          </Button>
        )}
      </Stack>
    </Stack>
  )
}
