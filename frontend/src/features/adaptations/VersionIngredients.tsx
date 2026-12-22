import SwapHorizOutlined from '@mui/icons-material/SwapHorizOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { AdaptationDetailDto, UnitRefDto } from '../../api/types'
import { forServings } from '../assistant/assistantLabels'
import { formatAmount, formatNumber } from '../recipes/page/format'

const quantity = (amount: number | null, unit: UnitRefDto | null) =>
  amount === null ? 'за смаком' : `${formatAmount(amount, unit?.abbreviation)} ${unit?.abbreviation ?? ''}`.trim()

/** Інгредієнти версії: замінені рядки підсвічено, під ними — що було в оригіналі. */
export function VersionIngredients({ version }: { version: AdaptationDetailDto }) {
  return (
    <Card sx={{ position: { md: 'sticky' }, top: { md: 88 } }}>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'baseline' }}>
            <Typography variant="h5" component="h2">
              Інгредієнти
            </Typography>
            <Typography>{forServings(version.servings)}</Typography>
          </Stack>
          {version.groups.map((group) => (
            <Box key={group.id} component="section">
              {group.title && (
                <Typography variant="subtitle1" component="h3" sx={{ fontWeight: 600, mb: 0.5 }}>
                  {group.title}
                </Typography>
              )}
              <Box component="ul" sx={{ listStyle: 'none', p: 0, m: 0 }}>
                {group.ingredients.map((item) => (
                  <Box
                    component="li"
                    key={item.id}
                    sx={{
                      py: 1,
                      borderBottom: 1,
                      borderColor: 'divider',
                      ...(item.original && { bgcolor: 'action.selected', px: 1, borderLeft: 4, borderLeftColor: 'primary.main' }),
                    }}
                  >
                    <Stack direction="row" spacing={1} sx={{ justifyContent: 'space-between' }}>
                      <Typography component="span" sx={{ fontWeight: item.original ? 600 : 400 }}>
                        {item.original && <SwapHorizOutlined sx={{ fontSize: 18, verticalAlign: 'text-bottom', mr: 0.5 }} titleAccess="Замінено" />}
                        {item.name}
                        {(item.note || item.isOptional) && (
                          <Typography component="span" variant="body2" color="textSecondary">
                            {item.note ? `, ${item.note}` : ''}
                            {item.isOptional ? " (необов'язково)" : ''}
                          </Typography>
                        )}
                      </Typography>
                      <Box sx={{ textAlign: 'right', whiteSpace: 'nowrap', fontWeight: item.amount === null ? 400 : 600 }}>
                        {quantity(item.amount, item.unit)}
                        {item.exactAmount !== null && (
                          <Typography component="span" variant="caption" color="textSecondary" sx={{ display: 'block' }}>
                            точно {formatNumber(item.exactAmount)}
                          </Typography>
                        )}
                      </Box>
                    </Stack>
                    {item.original && (
                      <Typography variant="body2" color="textSecondary">
                        Замість:{' '}
                        <s>
                          {item.original.name}, {quantity(item.original.amount, item.original.unit)}
                        </s>
                      </Typography>
                    )}
                    {item.comment && <Typography variant="body2">{item.comment}</Typography>}
                  </Box>
                ))}
              </Box>
            </Box>
          ))}
        </Stack>
      </CardContent>
    </Card>
  )
}
