import { useState } from 'react'
import ExpandMoreOutlined from '@mui/icons-material/ExpandMoreOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Collapse from '@mui/material/Collapse'
import Typography from '@mui/material/Typography'
import type { MenuIngredientDto, RecipeCardDto } from '../../api/types'
import { RecipeEmbedCard } from '../blog/RecipeEmbedCard'
import { formatAmount, formatNumber } from '../recipes/page/format'
import { guestsGenitive } from './menuLabels'

interface MenuDishProps {
  recipe: RecipeCardDto
  /** undefined — ще завантажується */
  ingredients: MenuIngredientDto[] | undefined
  guests: number
  /** Триває перерахунок на іншу кількість гостей */
  stale: boolean
}

/** Страва сету: картка рецепта (з автором) і розкривний список інгредієнтів на N гостей. */
export function MenuDish({ recipe, ingredients, guests, stale }: MenuDishProps) {
  const [open, setOpen] = useState(false)
  return (
    <Box>
      <RecipeEmbedCard recipe={recipe} showLabel={false} />
      {ingredients && ingredients.length > 0 && (
        <>
          <Button
            size="small"
            onClick={() => setOpen((v) => !v)}
            aria-expanded={open}
            endIcon={<ExpandMoreOutlined sx={{ transform: open ? 'rotate(180deg)' : 'none', transition: 'transform 150ms' }} />}
            sx={{ mt: 0.5 }}
          >
            Інгредієнти на {guestsGenitive(guests)}
          </Button>
          <Collapse in={open} unmountOnExit>
            <Box component="ul" sx={{ listStyle: 'none', p: 0, m: 0, mt: 0.5, px: 1, opacity: stale ? 0.55 : 1, transition: 'opacity 150ms' }}>
              {ingredients.map((item, index) => (
                <Box component="li" key={index} sx={{ display: 'flex', gap: 2, justifyContent: 'space-between', py: 0.5, borderBottom: 1, borderColor: 'divider' }}>
                  <Box sx={{ overflowWrap: 'anywhere', minWidth: 0 }}>
                    {item.name}
                    {(item.note || item.isOptional) && (
                      <Typography component="span" variant="body2" color="textSecondary">
                        {item.note ? `, ${item.note}` : ''}
                        {item.isOptional ? " (необов'язково)" : ''}
                      </Typography>
                    )}
                  </Box>
                  <Box sx={{ whiteSpace: 'nowrap', textAlign: 'right', fontWeight: 600 }}>
                    {item.amount === null ? (
                      <Typography component="span" variant="body2" color="textSecondary">
                        за смаком
                      </Typography>
                    ) : (
                      <>
                        {formatAmount(item.amount, item.unit?.abbreviation)} {item.unit?.abbreviation}
                        {item.exactAmount !== null && (
                          <Typography component="span" variant="caption" color="textSecondary" sx={{ display: 'block', fontWeight: 400 }}>
                            точно {formatNumber(item.exactAmount)}
                          </Typography>
                        )}
                      </>
                    )}
                  </Box>
                </Box>
              ))}
            </Box>
          </Collapse>
        </>
      )}
    </Box>
  )
}
