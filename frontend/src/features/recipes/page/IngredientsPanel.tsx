import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import RemoveOutlined from '@mui/icons-material/RemoveOutlined'
import SwapHorizOutlined from '@mui/icons-material/SwapHorizOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Checkbox from '@mui/material/Checkbox'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { recipesApi } from '../../../api/recipes'
import type { RecipeDetailDto, ScaledIngredientDto } from '../../../api/types'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { plural } from '../../../lib/plural'
import type { OpenAssistant } from '../../assistant/assistantState'
import { AddToShoppingListButton } from '../../shopping/AddToShoppingListButton'
import { formatAmount, formatNumber } from './format'

const MIN_SERVINGS = 1
const MAX_SERVINGS = 100

/** Галочки «вже є» живуть у браузері: повернувшись до рецепта, користувач бачить, що вже приготував. */
function useHaveList(recipeId: string) {
  const key = `culinarysocial.have.${recipeId}`
  const [checked, setChecked] = useState<Set<string>>(() => {
    try {
      return new Set<string>(JSON.parse(localStorage.getItem(key) ?? '[]') as string[])
    } catch {
      return new Set()
    }
  })

  const toggle = (id: string) =>
    setChecked((prev) => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      try {
        localStorage.setItem(key, JSON.stringify([...next]))
      } catch {
        // приватний режим або переповнене сховище — галочки просто не збережуться
      }
      return next
    })

  return { checked, toggle }
}

interface IngredientsPanelProps {
  recipe: RecipeDetailDto
  /** Немає — рецепт не опубліковано, помічник недоступний */
  onOpenAssistant?: OpenAssistant
}

/**
 * Інгредієнти з перемикачем порцій. Перерахунок робить бекенд (Domain: QuantityScaler) —
 * одне джерело правди для сторінки, сетів меню й списку покупок.
 */
export function IngredientsPanel({ recipe, onOpenAssistant }: IngredientsPanelProps) {
  const [servings, setServings] = useState(recipe.servings)
  const debouncedServings = useDebouncedValue(servings, 300)
  const { checked, toggle } = useHaveList(recipe.id)

  const scaled = useQuery({
    queryKey: ['recipes', recipe.id, 'scale', debouncedServings],
    queryFn: ({ signal }) => recipesApi.scale(recipe.id, debouncedServings, signal),
    enabled: debouncedServings !== recipe.servings,
    placeholderData: keepPreviousData,
    staleTime: Infinity,
  })

  const isBase = servings === recipe.servings
  const byId = new Map<string, ScaledIngredientDto>(
    !isBase && scaled.data ? scaled.data.ingredients.map((i) => [i.id, i]) : [],
  )
  const waiting = !isBase && (scaled.isFetching || debouncedServings !== servings)

  const change = (delta: number) => setServings((s) => Math.min(MAX_SERVINGS, Math.max(MIN_SERVINGS, s + delta)))

  return (
    <Card sx={{ position: { md: 'sticky' }, top: { md: 88 } }}>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" sx={{ alignItems: 'center', justifyContent: 'space-between' }}>
            <Typography variant="h5" component="h2">
              Інгредієнти
            </Typography>
            <Stack direction="row" sx={{ alignItems: 'center' }} aria-label="Кількість порцій">
              <IconButton size="small" onClick={() => change(-1)} disabled={servings <= MIN_SERVINGS} aria-label="Менше порцій" sx={{ displayPrint: 'none' }}>
                <RemoveOutlined fontSize="small" />
              </IconButton>
              <Typography sx={{ minWidth: 92, textAlign: 'center' }} aria-live="polite">
                {servings} {servingsWord(servings)}
              </Typography>
              <IconButton size="small" onClick={() => change(1)} disabled={servings >= MAX_SERVINGS} aria-label="Більше порцій" sx={{ displayPrint: 'none' }}>
                <AddOutlined fontSize="small" />
              </IconButton>
            </Stack>
          </Stack>
          {!isBase && (
            <Typography variant="caption" color="textSecondary" sx={{ mt: -1 }}>
              Перераховано з {recipe.servings} {servingsWord(recipe.servings)}.{' '}
              <Box component="button" type="button" onClick={() => setServings(recipe.servings)} sx={{ all: 'unset', cursor: 'pointer', textDecoration: 'underline', displayPrint: 'none' }}>
                Повернути
              </Box>
              {onOpenAssistant && (
                <>
                  {' · '}
                  <Box component="button" type="button" onClick={() => onOpenAssistant({ tab: 'servings', servings })} sx={{ all: 'unset', cursor: 'pointer', textDecoration: 'underline', displayPrint: 'none' }}>
                    Поради щодо масштабування
                  </Box>
                </>
              )}
            </Typography>
          )}

          <Box sx={{ opacity: waiting ? 0.55 : 1, transition: 'opacity 150ms' }}>
            {recipe.ingredientGroups.map((group) => (
              <Box key={group.id} component="section" sx={{ '& + &': { mt: 2 } }}>
                {group.title && (
                  <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600, mb: 0.5 }}>
                    {group.title}
                  </Typography>
                )}
                <Box component="ul" sx={{ listStyle: 'none', p: 0, m: 0 }}>
                  {group.ingredients.map((item) => {
                    const scaledItem = byId.get(item.id)
                    const amount = isBase ? item.amount : (scaledItem?.amount ?? item.amount)
                    const unit = isBase ? item.unit : (scaledItem?.unit ?? item.unit)
                    const exact = isBase ? null : (scaledItem?.exactAmount ?? null)
                    const have = checked.has(item.id)
                    return (
                      <Box
                        component="li"
                        key={item.id}
                        sx={{ display: 'flex', alignItems: 'flex-start', gap: 1, py: 0.5, borderBottom: 1, borderColor: 'divider' }}
                      >
                        <Checkbox
                          size="small"
                          checked={have}
                          onChange={() => toggle(item.id)}
                          slotProps={{ input: { 'aria-label': `${item.name}: вже є` } }}
                          sx={{ p: 0.5, displayPrint: 'none' }}
                        />
                        <Box sx={{ flexGrow: 1, pt: 0.5, textDecoration: have ? 'line-through' : 'none', color: have ? 'text.disabled' : 'text.primary' }}>
                          {item.name}
                          {(item.note || item.isOptional) && (
                            <Typography component="span" variant="body2" color="textSecondary">
                              {item.note ? `, ${item.note}` : ''}
                              {item.isOptional ? ' (необов\'язково)' : ''}
                            </Typography>
                          )}
                        </Box>
                        <Box sx={{ pt: 0.5, textAlign: 'right', whiteSpace: 'nowrap', fontWeight: 600, color: have ? 'text.disabled' : 'text.primary' }}>
                          {amount === null ? (
                            <Typography component="span" variant="body2" color="textSecondary">
                              за смаком
                            </Typography>
                          ) : (
                            <>
                              {formatAmount(amount, unit?.abbreviation)} {unit?.abbreviation}
                              {exact !== null && (
                                <Typography component="span" variant="caption" color="textSecondary" sx={{ display: 'block', fontWeight: 400 }}>
                                  точно {formatNumber(exact)}
                                </Typography>
                              )}
                            </>
                          )}
                        </Box>
                        {onOpenAssistant && (
                          <Tooltip title="Чим замінити?">
                            <IconButton
                              size="small"
                              aria-label={`Чим замінити: ${item.name}`}
                              onClick={() => onOpenAssistant({ tab: 'substitute', itemId: item.id })}
                              sx={{ p: 0.5, displayPrint: 'none' }}
                            >
                              <SwapHorizOutlined fontSize="small" />
                            </IconButton>
                          </Tooltip>
                        )}
                      </Box>
                    )
                  })}
                </Box>
              </Box>
            ))}
          </Box>

          {recipe.status === 'Published' && <AddToShoppingListButton recipeId={recipe.id} servings={servings} excludedItemIds={[...checked]} />}
        </Stack>
      </CardContent>
    </Card>
  )
}

const servingsWord = (n: number) => plural(n, ['порція', 'порції', 'порцій'])
