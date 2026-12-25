import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { plural } from '../../../lib/plural'
import { formatAmount } from '../page/format'
import type { CookingIngredients } from './cookingTypes'

/** Інгредієнти під рукою в режимі готування: лише читання, кількості — на вибрані порції. */
export function CookingIngredientsList({ servings, groups }: CookingIngredients) {
  return (
    <Stack spacing={2}>
      <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'baseline', gap: 1 }}>
        <Typography variant="h6" component="h2">
          Інгредієнти
        </Typography>
        <Typography color="textSecondary">
          {servings} {plural(servings, ['порція', 'порції', 'порцій'])}
        </Typography>
      </Stack>
      {groups.map((group) => (
        <Box key={group.id}>
          {group.title && <Typography sx={{ fontWeight: 600, mb: 0.5 }}>{group.title}</Typography>}
          <Box component="ul" sx={{ listStyle: 'none', p: 0, m: 0 }}>
            {group.ingredients.map((item) => (
              <Stack component="li" key={item.id} direction="row" spacing={1} sx={{ py: 0.75, borderBottom: 1, borderColor: 'divider', justifyContent: 'space-between' }}>
                <Typography component="span" sx={{ minWidth: 0, overflowWrap: 'anywhere' }}>
                  {item.name}
                  {(item.note || item.isOptional) && (
                    <Typography component="span" variant="body2" color="textSecondary">
                      {item.note ? `, ${item.note}` : ''}
                      {item.isOptional ? " (необов'язково)" : ''}
                    </Typography>
                  )}
                </Typography>
                <Typography component="span" sx={{ whiteSpace: 'nowrap', fontWeight: item.amount === null ? 400 : 600 }}>
                  {item.amount === null ? 'за смаком' : `${formatAmount(item.amount, item.unit?.abbreviation)} ${item.unit?.abbreviation ?? ''}`}
                </Typography>
              </Stack>
            ))}
          </Box>
        </Box>
      ))}
    </Stack>
  )
}
