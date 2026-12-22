import Box from '@mui/material/Box'
import Checkbox from '@mui/material/Checkbox'
import Chip from '@mui/material/Chip'
import Divider from '@mui/material/Divider'
import FormControlLabel from '@mui/material/FormControlLabel'
import FormGroup from '@mui/material/FormGroup'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import Link from '@mui/material/Link'
import { Link as RouterLink } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import type { Difficulty } from '../../../api/types'
import { IngredientAutocomplete } from '../../dictionaries/IngredientAutocomplete'
import { useDictionary } from '../../dictionaries/useDictionaries'
import { DIFFICULTY_LABELS } from '../labels'
import { DIET_OPTIONS, TIME_OPTIONS, type CatalogFilters } from './catalogFilters'
import { useIngredientNames } from './useIngredientNames'

interface FiltersPanelProps {
  filters: CatalogFilters
  onChange: (patch: Partial<CatalogFilters>) => void
}

const toggle = <T,>(list: T[], value: T) => (list.includes(value) ? list.filter((x) => x !== value) : [...list, value])

/** Панель фільтрів каталогу (специфікація: «Каталог і пошук»). Кожна зміна одразу йде в URL. */
export function FiltersPanel({ filters, onChange }: FiltersPanelProps) {
  const { data: categories = [] } = useDictionary('categories')
  const { data: cuisines = [] } = useDictionary('cuisines')
  const { data: tags = [] } = useDictionary('tags')
  const { data: allergens = [] } = useDictionary('allergens')
  const ingredientName = useIngredientNames([...filters.include, ...filters.exclude])
  const { user } = useAuth()

  const select = (label: string, value: string, options: { value: string; label: string }[], onSelect: (v: string) => void) => (
    <TextField select size="small" label={label} fullWidth value={value} onChange={(e) => onSelect(e.target.value)}>
      <MenuItem value="">Будь-яка</MenuItem>
      {options.map((o) => (
        <MenuItem key={o.value} value={o.value}>
          {o.label}
        </MenuItem>
      ))}
    </TextField>
  )

  return (
    <Stack spacing={2.5}>
      {user && (
        <Box>
          <FormControlLabel
            control={<Switch checked={filters.useDietProfile} onChange={(e) => onChange({ useDietProfile: e.target.checked })} />}
            label="Врахувати мій харчовий профіль"
          />
          <Typography variant="caption" color="text.secondary" component="p" sx={{ pl: 6, mt: -0.5 }}>
            Без ваших алергенів і нелюбимих інгредієнтів.{' '}
            <Link component={RouterLink} to="/settings?tab=diet">
              Налаштувати
            </Link>
          </Typography>
        </Box>
      )}
      {select('Категорія', filters.category, categories.map((c) => ({ value: c.slug, label: c.name })), (v) => onChange({ category: v }))}
      {select('Кухня', filters.cuisine, cuisines.map((c) => ({ value: c.slug, label: c.name })), (v) => onChange({ cuisine: v }))}
      {select(
        'Складність',
        filters.difficulty,
        (Object.keys(DIFFICULTY_LABELS) as Difficulty[]).map((d) => ({ value: d, label: DIFFICULTY_LABELS[d] })),
        (v) => onChange({ difficulty: v as Difficulty | '' }),
      )}
      <TextField
        select
        size="small"
        label="Час приготування"
        fullWidth
        value={filters.maxMinutes ?? ''}
        onChange={(e) => onChange({ maxMinutes: e.target.value === '' ? null : Number(e.target.value) })}
      >
        <MenuItem value="">Будь-який</MenuItem>
        {TIME_OPTIONS.map((m) => (
          <MenuItem key={m} value={m}>
            до {m < 60 ? `${m} хв` : `${m / 60} год`}
          </MenuItem>
        ))}
      </TextField>
      {tags.length > 0 && select('Тег', filters.tag, tags.map((t) => ({ value: t.slug, label: t.name })), (v) => onChange({ tag: v }))}

      <Divider />

      <FilterGroup title="Дієта">
        <FormGroup>
          {DIET_OPTIONS.map((d) => (
            <FormControlLabel
              key={d.value}
              control={<Checkbox size="small" checked={filters.diet.includes(d.value)} onChange={() => onChange({ diet: toggle(filters.diet, d.value) })} />}
              label={d.label}
            />
          ))}
        </FormGroup>
      </FilterGroup>

      <FilterGroup title="Без алергенів">
        <Box sx={{ display: 'grid', gridTemplateColumns: '1fr 1fr', columnGap: 1 }}>
          {allergens.map((a) => (
            <FormControlLabel
              key={a.slug}
              control={
                <Checkbox
                  size="small"
                  checked={filters.withoutAllergens.includes(a.slug)}
                  onChange={() => onChange({ withoutAllergens: toggle(filters.withoutAllergens, a.slug) })}
                />
              }
              label={<Typography variant="body2">{a.name}</Typography>}
            />
          ))}
        </Box>
      </FilterGroup>

      <Divider />

      {(['include', 'exclude'] as const).map((kind) => (
        <FilterGroup key={kind} title={kind === 'include' ? 'Містить інгредієнти' : 'Не містить інгредієнтів'}>
          <Stack spacing={1}>
            <IngredientAutocomplete
              label={kind === 'include' ? 'Додати інгредієнт' : 'Виключити інгредієнт'}
              size="small"
              allowSuggest={false}
              value={null}
              onChange={(ingredient) => {
                if (!ingredient) return
                const other = kind === 'include' ? 'exclude' : 'include'
                // один інгредієнт не може бути водночас «містить» і «не містить»
                onChange({
                  [kind]: filters[kind].includes(ingredient.id) ? filters[kind] : [...filters[kind], ingredient.id],
                  [other]: filters[other].filter((id) => id !== ingredient.id),
                })
              }}
            />
            {filters[kind].length > 0 && (
              <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {filters[kind].map((id) => (
                  <Chip
                    key={id}
                    size="small"
                    color={kind === 'include' ? 'success' : 'error'}
                    variant="outlined"
                    label={ingredientName(id)}
                    onDelete={() => onChange({ [kind]: filters[kind].filter((x) => x !== id) })}
                  />
                ))}
              </Stack>
            )}
          </Stack>
        </FilterGroup>
      ))}

      <Divider />

      <FormGroup>
        <FormControlLabel
          control={<Switch checked={filters.minRating === 4} onChange={(e) => onChange({ minRating: e.target.checked ? 4 : null })} />}
          label="Рейтинг від 4"
        />
        <FormControlLabel
          control={<Switch checked={filters.verifiedOnly} onChange={(e) => onChange({ verifiedOnly: e.target.checked })} />}
          label="Лише верифіковані кухарі"
        />
        <FormControlLabel
          control={<Switch checked={filters.signatureOnly} onChange={(e) => onChange({ signatureOnly: e.target.checked })} />}
          label="Лише фірмові рецепти"
        />
      </FormGroup>
    </Stack>
  )
}

function FilterGroup({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <Box component="fieldset" sx={{ border: 0, p: 0, m: 0 }}>
      <Typography component="legend" variant="subtitle2" sx={{ mb: 0.5 }}>
        {title}
      </Typography>
      {children}
    </Box>
  )
}
