import Autocomplete from '@mui/material/Autocomplete'
import Checkbox from '@mui/material/Checkbox'
import FormControlLabel from '@mui/material/FormControlLabel'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import type { IngredientInput } from '../../api/types'
import { useDictionary } from '../dictionaries/useDictionaries'

interface IngredientFieldsProps {
  value: IngredientInput
  onChange: (value: IngredientInput) => void
  /** Помилки сервера за полем */
  errors: Partial<Record<keyof IngredientInput, string>>
}

/** Картка інгредієнта довідника: від неї залежать мітки дієт і алергени рецептів. */
export function IngredientFields({ value, onChange, errors }: IngredientFieldsProps) {
  const categories = useDictionary('ingredient-categories').data ?? []
  const allergens = useDictionary('allergens').data ?? []
  const set = (patch: Partial<IngredientInput>) => onChange({ ...value, ...patch })

  return (
    <Stack spacing={2}>
      <TextField
        label="Назва"
        required
        value={value.name}
        onChange={(e) => set({ name: e.target.value })}
        error={Boolean(errors.name)}
        helperText={errors.name}
        slotProps={{ htmlInput: { maxLength: 100 } }}
      />
      <TextField
        select
        label="Категорія"
        required
        value={categories.length > 0 ? value.categoryId : ''}
        onChange={(e) => set({ categoryId: e.target.value })}
        error={Boolean(errors.categoryId)}
        helperText={errors.categoryId}
      >
        {categories.map((c) => (
          <MenuItem key={c.id} value={c.id}>
            {c.name}
          </MenuItem>
        ))}
      </TextField>
      <Autocomplete
        multiple
        options={allergens}
        getOptionLabel={(a) => a.name}
        value={allergens.filter((a) => value.allergenIds.includes(a.id))}
        onChange={(_, next) => set({ allergenIds: next.map((a) => a.id) })}
        renderInput={(params) => <TextField {...params} label="Алергени" error={Boolean(errors.allergenIds)} helperText={errors.allergenIds} />}
      />
      <Autocomplete
        multiple
        freeSolo
        options={[] as string[]}
        value={value.synonyms}
        onChange={(_, next) => set({ synonyms: next.map((s) => s.trim()).filter(Boolean) })}
        renderInput={(params) => (
          <TextField {...params} label="Синоніми" error={Boolean(errors.synonyms)} helperText={errors.synonyms ?? 'Інші назви для пошуку. Після кожної натисніть Enter.'} />
        )}
      />
      <Stack>
        <FormControlLabel
          control={<Checkbox checked={value.isVegan} onChange={(e) => set({ isVegan: e.target.checked, isVegetarian: e.target.checked || value.isVegetarian })} />}
          label="Веганський"
        />
        <FormControlLabel
          control={<Checkbox checked={value.isVegetarian} disabled={value.isVegan} onChange={(e) => set({ isVegetarian: e.target.checked })} />}
          label="Вегетаріанський"
        />
        <FormControlLabel
          control={<Checkbox checked={value.isBasic} onChange={(e) => set({ isBasic: e.target.checked })} />}
          label="Базовий продукт (не враховується в пошуку за залишками)"
        />
      </Stack>
    </Stack>
  )
}
