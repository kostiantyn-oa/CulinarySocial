import { useState } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import BookmarkAddOutlined from '@mui/icons-material/BookmarkAddOutlined'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { assistantApi } from '../../api/assistant'
import type { RecipeDetailDto } from '../../api/types'
import { AssistantAnswer } from './AssistantAnswer'
import { AssistantError } from './AssistantError'
import { forServings } from './assistantLabels'
import type { VersionDraft } from '../adaptations/versionDraft'
import { useAssistantRequest } from './useAssistantRequest'

const MAX_SERVINGS = 100

interface ServingsTabProps {
  recipe: RecipeDetailDto
  initialServings: number | null
  onSave: (draft: VersionDraft) => void
}

/** Поради щодо масштабування. Самі кількості рахує код — перемикач порцій у списку інгредієнтів. */
export function ServingsTab({ recipe, initialServings, onSave }: ServingsTabProps) {
  const [text, setText] = useState(String(initialServings ?? Math.min(MAX_SERVINGS, recipe.servings * 2)))
  const request = useAssistantRequest(assistantApi.scalingTips)
  const result = request.data

  const servings = Number(text)
  const isNumber = Number.isInteger(servings) && servings >= 1 && servings <= MAX_SERVINGS
  const hint = !isNumber ? `Ціле число від 1 до ${MAX_SERVINGS}` : servings === recipe.servings ? 'Стільки порцій і в рецепті' : ' '

  return (
    <Stack spacing={2.5}>
      <Typography variant="body2">
        Кількості перераховує перемикач порцій біля інгредієнтів. Помічник підкаже решту: посуд, час і температуру, спеції.
      </Typography>
      <TextField
        label="Скільки порцій готуєте"
        type="number"
        value={text}
        onChange={(e) => {
          setText(e.target.value)
          request.reset()
        }}
        error={!isNumber}
        helperText={hint}
        slotProps={{ htmlInput: { min: 1, max: MAX_SERVINGS, inputMode: 'numeric' } }}
      />
      <Button
        variant="contained"
        startIcon={<AutoAwesomeOutlined />}
        loading={request.isPending}
        loadingPosition="start"
        disabled={!isNumber || servings === recipe.servings}
        onClick={() => request.mutate({ recipeId: recipe.id, servings })}
      >
        {request.isPending ? 'Готуємо поради…' : 'Отримати поради'}
      </Button>

      {request.isError && <AssistantError error={request.error} />}

      {result && (
        <AssistantAnswer meta={result.meta}>
          <Typography variant="body2" color="textSecondary">
            Якщо готуєте {forServings(result.servings)} замість {result.baseServings}:
          </Typography>
          <Stack component="ul" spacing={1} sx={{ m: 0, pl: 2.5 }}>
            {result.tips.map((tip) => (
              <Typography component="li" key={tip}>
                {tip}
              </Typography>
            ))}
          </Stack>
          <Button
            variant="outlined"
            startIcon={<BookmarkAddOutlined />}
            onClick={() =>
              onSave({
                title: forServings(result.servings),
                baseServings: recipe.servings,
                servings: result.servings,
                notes: result.tips.map((t) => `• ${t}`).join('\n'),
                replacements: [],
              })
            }
          >
            Зберегти у мою версію
          </Button>
        </AssistantAnswer>
      )}
    </Stack>
  )
}
