import Autocomplete from '@mui/material/Autocomplete'
import TextField from '@mui/material/TextField'
import { useDictionary } from '../dictionaries/useDictionaries'

interface TagsFieldProps {
  value: string[]
  onChange: (tagIds: string[]) => void
  max: number
  error?: string
}

/** Теги з довідника — для поста й сету меню. */
export function TagsField({ value, onChange, max, error }: TagsFieldProps) {
  const { data: tags = [] } = useDictionary('tags')
  return (
    <Autocomplete
      multiple
      options={tags}
      value={tags.filter((t) => value.includes(t.id))}
      onChange={(_, selected) => onChange(selected.map((t) => t.id))}
      getOptionLabel={(t) => t.name}
      getOptionDisabled={(t) => value.length >= max && !value.includes(t.id)}
      isOptionEqualToValue={(a, b) => a.id === b.id}
      noOptionsText="Тегів не знайдено"
      renderInput={(params) => <TextField {...params} label="Теги" error={Boolean(error)} helperText={error ?? `До ${max} тегів`} />}
    />
  )
}
