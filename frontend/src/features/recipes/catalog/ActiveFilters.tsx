import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import { useAllergenNames, useDictionary } from '../../dictionaries/useDictionaries'
import { DIFFICULTY_LABELS } from '../labels'
import { DIET_OPTIONS, EMPTY_FILTERS, type CatalogFilters } from './catalogFilters'
import { useIngredientNames } from './useIngredientNames'

interface Props {
  filters: CatalogFilters
  onChange: (patch: Partial<CatalogFilters>) => void
}

/** Увімкнені фільтри чипами з хрестиком + «Скинути все». */
export function ActiveFilters({ filters, onChange }: Props) {
  const { data: categories = [] } = useDictionary('categories')
  const { data: cuisines = [] } = useDictionary('cuisines')
  const { data: tags = [] } = useDictionary('tags')
  const allergenName = useAllergenNames()
  const ingredientName = useIngredientNames([...filters.include, ...filters.exclude])
  const nameOf = (list: { slug: string; name: string }[], slug: string) => list.find((x) => x.slug === slug)?.name ?? slug

  const chips: { key: string; label: string; remove: Partial<CatalogFilters> }[] = [
    ...(filters.category ? [{ key: 'category', label: nameOf(categories, filters.category), remove: { category: '' } }] : []),
    ...(filters.cuisine ? [{ key: 'cuisine', label: `${nameOf(cuisines, filters.cuisine)} кухня`, remove: { cuisine: '' } }] : []),
    ...(filters.tag ? [{ key: 'tag', label: `#${nameOf(tags, filters.tag)}`, remove: { tag: '' } }] : []),
    ...(filters.difficulty ? [{ key: 'difficulty', label: DIFFICULTY_LABELS[filters.difficulty], remove: { difficulty: '' as const } }] : []),
    ...(filters.maxMinutes ? [{ key: 'time', label: `до ${filters.maxMinutes} хв`, remove: { maxMinutes: null } }] : []),
    ...filters.diet.map((d) => ({
      key: `diet-${d}`,
      label: DIET_OPTIONS.find((o) => o.value === d)?.label ?? d,
      remove: { diet: filters.diet.filter((x) => x !== d) },
    })),
    ...filters.withoutAllergens.map((a) => ({
      key: `allergen-${a}`,
      label: `Без: ${allergenName(a).toLowerCase()}`,
      remove: { withoutAllergens: filters.withoutAllergens.filter((x) => x !== a) },
    })),
    ...filters.include.map((id) => ({ key: `inc-${id}`, label: `+ ${ingredientName(id)}`, remove: { include: filters.include.filter((x) => x !== id) } })),
    ...filters.exclude.map((id) => ({ key: `exc-${id}`, label: `− ${ingredientName(id)}`, remove: { exclude: filters.exclude.filter((x) => x !== id) } })),
    ...(filters.minRating ? [{ key: 'rating', label: `Рейтинг від ${filters.minRating}`, remove: { minRating: null } }] : []),
    ...(filters.verifiedOnly ? [{ key: 'verified', label: 'Верифіковані кухарі', remove: { verifiedOnly: false } }] : []),
    ...(filters.signatureOnly ? [{ key: 'signature', label: 'Фірмові', remove: { signatureOnly: false } }] : []),
    ...(filters.useDietProfile ? [{ key: 'diet-profile', label: 'Мій харчовий профіль', remove: { useDietProfile: false } }] : []),
  ]

  if (chips.length === 0) return null

  return (
    <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
      {chips.map((c) => (
        <Chip key={c.key} label={c.label} onDelete={() => onChange(c.remove)} size="small" />
      ))}
      <Button size="small" onClick={() => onChange({ ...EMPTY_FILTERS, q: filters.q, sort: filters.sort })}>
        Скинути все
      </Button>
    </Stack>
  )
}
