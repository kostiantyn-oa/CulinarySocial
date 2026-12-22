import { useEffect, useRef, useState, type FormEvent } from 'react'
import SendOutlined from '@mui/icons-material/SendOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { assistantApi } from '../../api/assistant'
import type { AssistantMeta, RecipeDetailDto } from '../../api/types'
import { AssistantAnswer } from './AssistantAnswer'
import { AssistantError } from './AssistantError'
import { useAssistantRequest } from './useAssistantRequest'

/** Стільки останніх реплік бачить помічник (специфікація); бекенд обрізає так само */
const HISTORY_LIMIT = 6
const QUESTION_MAX = 500
const EXAMPLES = ['Як зрозуміти, що страва готова?', 'Чи можна заморозити?', 'З чим подавати?']

interface Turn {
  question: string
  answer: string
  meta: AssistantMeta
}

/** Питання щодо рецепта. Розмова живе, поки відкрита сторінка: на сервері вона не зберігається. */
export function ChatTab({ recipe }: { recipe: RecipeDetailDto }) {
  const [turns, setTurns] = useState<Turn[]>([])
  const [text, setText] = useState('')
  const request = useAssistantRequest(assistantApi.ask)
  const endRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (turns.length > 0) endRef.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' })
  }, [turns.length])

  const ask = (raw: string) => {
    const question = raw.trim()
    if (!question || request.isPending) return
    const history = turns
      .flatMap((t) => [
        { isUser: true, text: t.question },
        { isUser: false, text: t.answer },
      ])
      .slice(-HISTORY_LIMIT)
    request.mutate(
      { recipeId: recipe.id, question, history },
      {
        onSuccess: ({ answer, meta }) => {
          setTurns((prev) => [...prev, { question, answer, meta }])
          setText('') // після помилки текст лишається — можна спробувати ще раз
        },
      },
    )
  }

  return (
    <Stack spacing={2.5}>
      {turns.length === 0 && (
        <Stack spacing={1}>
          <Typography variant="body2">Запитайте про цей рецепт: техніку, продукти, зберігання чи подачу.</Typography>
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {EXAMPLES.map((e) => (
              <Chip key={e} label={e} variant="outlined" onClick={() => ask(e)} disabled={request.isPending} />
            ))}
          </Stack>
        </Stack>
      )}

      {turns.map((t) => (
        <Stack key={t.meta.requestId} spacing={1.5}>
          <Question text={t.question} />
          <AssistantAnswer meta={t.meta} showDisclaimer>
            <Typography sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{t.answer}</Typography>
          </AssistantAnswer>
        </Stack>
      ))}
      {request.isPending && request.variables && (
        <>
          <Question text={request.variables.question} />
          <Typography variant="body2" color="textSecondary" role="status">
            Помічник думає…
          </Typography>
        </>
      )}
      {request.isError && <AssistantError error={request.error} />}

      <Stack
        component="form"
        spacing={1}
        noValidate
        onSubmit={(e: FormEvent) => {
          e.preventDefault()
          ask(text)
        }}
      >
        <TextField
          label="Ваше питання"
          multiline
          maxRows={5}
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={(e) => {
            // Enter надсилає, Shift+Enter — новий рядок; isComposing — набір через IME
            if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
              e.preventDefault()
              ask(text)
            }
          }}
          slotProps={{ htmlInput: { maxLength: QUESTION_MAX } }}
        />
        <Button type="submit" variant="contained" startIcon={<SendOutlined />} loading={request.isPending} loadingPosition="start" disabled={!text.trim()}>
          Запитати
        </Button>
        {turns.length > 0 && (
          <Typography variant="caption" color="textSecondary">
            Помічник пам'ятає кілька останніх реплік. Після закриття сторінки розмова зникне.
          </Typography>
        )}
      </Stack>
      <div ref={endRef} />
    </Stack>
  )
}

function Question({ text }: { text: string }) {
  return (
    <Box sx={{ alignSelf: 'flex-end', maxWidth: '85%', bgcolor: 'primary.main', color: 'primary.contrastText', borderRadius: 1, px: 1.5, py: 1 }}>
      <Typography variant="body2" sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>
        {text}
      </Typography>
    </Box>
  )
}
