import { useState } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import Button from '@mui/material/Button'
import Divider from '@mui/material/Divider'
import ListSubheader from '@mui/material/ListSubheader'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { assistantApi } from '../../api/assistant'
import type { RecipeDetailDto, ReplacementDto, SubstituteReason } from '../../api/types'
import { AssistantAnswer } from './AssistantAnswer'
import { AssistantError } from './AssistantError'
import { ReplacementView } from './ReplacementView'
import { REASONS, forServings, replacementTitle, withoutAllergens } from './assistantLabels'
import type { VersionDraft } from '../adaptations/versionDraft'
import { toDraftReplacement } from '../adaptations/versionDraft'
import { useAssistantRequest } from './useAssistantRequest'

interface SubstituteTabProps {
  recipe: RecipeDetailDto
  initialItemId: string | null
  onSave: (draft: VersionDraft) => void
}

/** Заміна одного інгредієнта: ШІ пропонує до трьох варіантів, код відкидає небезпечні. */
export function SubstituteTab({ recipe, initialItemId, onSave }: SubstituteTabProps) {
  const [itemId, setItemId] = useState(initialItemId ?? '')
  const [reason, setReason] = useState<SubstituteReason>('NotAvailable')
  const request = useAssistantRequest(assistantApi.substitute)
  const result = request.data

  const save = (option: ReplacementDto) => {
    if (!result) return
    const item = recipe.ingredientGroups.flatMap((g) => g.ingredients).find((i) => i.id === result.recipeIngredientId)
    const replacement = toDraftReplacement(result.recipeIngredientId, result.originalName, option)
    if (!replacement) return
    onSave({
      title: (reason === 'Allergy' && withoutAllergens(item?.allergenSlugs ?? [])) || replacementTitle(result.originalName, option.name),
      baseServings: result.servings,
      servings: null,
      notes: null,
      replacements: [replacement],
    })
  }

  return (
    <Stack spacing={2.5}>
      <TextField
        select
        fullWidth
        label="Який інгредієнт замінити"
        value={itemId}
        onChange={(e) => {
          setItemId(e.target.value)
          request.reset() // відповідь стосувалася іншого інгредієнта
        }}
      >
        {recipe.ingredientGroups.flatMap((g) => [
          g.title ? <ListSubheader key={g.id}>{g.title}</ListSubheader> : null,
          ...g.ingredients.map((i) => (
            <MenuItem key={i.id} value={i.id}>
              {i.name}
            </MenuItem>
          )),
        ])}
      </TextField>

      <Stack spacing={1}>
        <Typography variant="body2" id="substitute-reason">
          Чому
        </Typography>
        <ToggleButtonGroup
          exclusive
          fullWidth
          size="small"
          aria-labelledby="substitute-reason"
          value={reason}
          onChange={(_, next: SubstituteReason | null) => {
            if (!next) return
            setReason(next)
            request.reset()
          }}
        >
          {REASONS.map((r) => (
            <ToggleButton key={r.value} value={r.value} sx={{ textTransform: 'none' }}>
              {r.label}
            </ToggleButton>
          ))}
        </ToggleButtonGroup>
      </Stack>

      <Button
        variant="contained"
        startIcon={<AutoAwesomeOutlined />}
        loading={request.isPending}
        loadingPosition="start"
        disabled={!itemId}
        onClick={() => request.mutate({ recipeId: recipe.id, recipeIngredientId: itemId, reason })}
      >
        {request.isPending ? 'Шукаємо заміну…' : 'Запропонувати заміну'}
      </Button>

      {request.isError && <AssistantError error={request.error} />}

      {result && (
        <AssistantAnswer meta={result.meta} showDisclaimer>
          {result.options.length === 0 ? (
            <Typography>
              Безпечної заміни для «{result.originalName}» не знайшлося: усі запропоновані варіанти містять ваші алергени або продукти, які ви не їсте.
            </Typography>
          ) : (
            <>
              <Typography variant="body2" color="textSecondary">
                Замість «{result.originalName}», {forServings(result.servings)}:
              </Typography>
              <Stack spacing={2} divider={<Divider />}>
                {result.options.map((o) => (
                  <ReplacementView key={o.name} replacement={o} onSave={() => save(o)} />
                ))}
              </Stack>
              {result.rejectedCount > 0 && (
                <Typography variant="body2" color="textSecondary">
                  Відкинуто варіантів, які вам не підходять: {result.rejectedCount}.
                </Typography>
              )}
            </>
          )}
        </AssistantAnswer>
      )}
    </Stack>
  )
}
