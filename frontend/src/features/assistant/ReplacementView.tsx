import BookmarkAddOutlined from '@mui/icons-material/BookmarkAddOutlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { ReplacementDto } from '../../api/types'
import { useAllergenNames } from '../dictionaries/useDictionaries'
import { formatAmount } from '../recipes/page/format'

interface ReplacementViewProps {
  replacement: ReplacementDto
  /** «Зберегти у мою версію» — лише для продуктів із довідника */
  onSave?: () => void
}

/** Одна запропонована заміна: продукт, кількість, вплив на смак і застереження від коду. */
export function ReplacementView({ replacement: r, onSave }: ReplacementViewProps) {
  const allergenName = useAllergenNames()
  return (
    <Stack spacing={0.75}>
      <Stack direction="row" spacing={2} sx={{ justifyContent: 'space-between', alignItems: 'baseline' }}>
        <Typography sx={{ fontWeight: 600 }}>{r.name}</Typography>
        <Typography sx={{ whiteSpace: 'nowrap', fontWeight: r.amount === null ? 400 : 600 }}>
          {r.amount === null ? 'за смаком' : `${formatAmount(r.amount, r.unit?.abbreviation)} ${r.unit?.abbreviation ?? ''}`}
        </Typography>
      </Stack>
      <Typography variant="body2">{r.effect}</Typography>
      {(r.allergenSlugs.length > 0 || r.violatesDiet) && (
        <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {r.allergenSlugs.map((a) => (
            <Chip key={a} size="small" color="warning" variant="outlined" label={`Містить: ${allergenName(a).toLowerCase()}`} />
          ))}
          {r.violatesDiet && <Chip size="small" color="warning" variant="outlined" label="Не за вашою дієтою" />}
        </Stack>
      )}
      {r.ingredientId === null && (
        <Alert severity="warning" sx={{ py: 0 }}>
          Цього продукту немає в нашому довіднику, тож його алергени невідомі й зберегти заміну не можна.
        </Alert>
      )}
      {onSave && r.ingredientId !== null && (
        <Button size="small" startIcon={<BookmarkAddOutlined />} onClick={onSave} aria-label={`Зберегти у мою версію: ${r.name}`} sx={{ alignSelf: 'flex-start', ml: -0.5 }}>
          Зберегти у мою версію
        </Button>
      )}
    </Stack>
  )
}
