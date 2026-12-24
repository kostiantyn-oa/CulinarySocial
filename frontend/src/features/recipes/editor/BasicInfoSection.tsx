import Autocomplete from '@mui/material/Autocomplete'
import Grid from '@mui/material/Grid'
import MenuItem from '@mui/material/MenuItem'
import TextField from '@mui/material/TextField'
import { Controller, useFormContext } from 'react-hook-form'
import type { Difficulty } from '../../../api/types'
import { muiField } from '../../../components/form/muiField'
import { useDictionary } from '../../dictionaries/useDictionaries'
import { ImageUpload } from '../../media/ImageUpload'
import { DIFFICULTY_LABELS } from '../labels'
import type { RecipeFormValues } from './formModel'
import { digitsOnly } from './numberInput'
import { SectionCard } from './SectionCard'

const DESCRIPTION_MAX = 500

export function BasicInfoSection() {
  const {
    register,
    control,
    watch,
    clearErrors,
    formState: { errors },
  } = useFormContext<RecipeFormValues>()
  const { data: cuisines = [] } = useDictionary('cuisines')
  const { data: categories = [] } = useDictionary('categories')
  const { data: tags = [] } = useDictionary('tags')
  const description = watch('description')

  return (
    <SectionCard title="Основне">
      <TextField label="Назва" required fullWidth {...muiField(register('title', { onChange: () => clearErrors('title') }), errors.title)} slotProps={{ htmlInput: { maxLength: 150 } }} />
      <TextField
        label="Короткий опис"
        fullWidth
        multiline
        minRows={2}
        {...muiField(register('description'), errors.description)}
        helperText={errors.description?.message ?? `${description.length}/${DESCRIPTION_MAX}`}
        slotProps={{ htmlInput: { maxLength: DESCRIPTION_MAX } }}
      />

      <Controller
        control={control}
        name="cover"
        render={({ field }) => <ImageUpload label="Обкладинка" value={field.value} onChange={field.onChange} deleteOnRemove={false} />}
      />

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 4 }}>
          <SelectField name="categoryId" label="Категорія" options={categories.map((c) => ({ value: c.id, label: c.name }))} allowEmpty />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <SelectField name="cuisineId" label="Кухня" options={cuisines.map((c) => ({ value: c.id, label: c.name }))} allowEmpty />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <SelectField
            name="difficulty"
            label="Складність"
            options={(Object.keys(DIFFICULTY_LABELS) as Difficulty[]).map((d) => ({ value: d, label: DIFFICULTY_LABELS[d] }))}
          />
        </Grid>

        {(['prepMinutes', 'cookMinutes', 'servings'] as const).map((name) => (
          <Grid key={name} size={{ xs: 12, sm: 4 }}>
            <Controller
              control={control}
              name={name}
              render={({ field, fieldState }) => (
                <TextField
                  label={{ prepMinutes: 'Підготовка, хв', cookMinutes: 'Приготування, хв', servings: 'Порцій' }[name]}
                  fullWidth
                  required={name === 'servings'}
                  value={field.value}
                  onChange={(e) => field.onChange(digitsOnly(e.target.value))}
                  onBlur={field.onBlur}
                  inputRef={field.ref}
                  error={Boolean(fieldState.error)}
                  helperText={fieldState.error?.message}
                  slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 5 } }}
                />
              )}
            />
          </Grid>
        ))}
      </Grid>

      <Controller
        control={control}
        name="tagIds"
        render={({ field, fieldState }) => (
          <Autocomplete
            multiple
            options={tags}
            value={tags.filter((t) => field.value.includes(t.id))}
            onChange={(_, value) => field.onChange(value.map((t) => t.id))}
            getOptionLabel={(t) => t.name}
            isOptionEqualToValue={(a, b) => a.id === b.id}
            noOptionsText="Тегів не знайдено"
            renderInput={(params) => (
              <TextField {...params} label="Теги" error={Boolean(fieldState.error)} helperText={fieldState.error?.message} />
            )}
          />
        )}
      />

      <TextField
        label="Відео на YouTube"
        placeholder="https://youtu.be/…"
        fullWidth
        {...muiField(register('videoUrl'), errors.videoUrl)}
      />
    </SectionCard>
  )
}

function SelectField({
  name,
  label,
  options,
  allowEmpty = false,
}: {
  name: 'categoryId' | 'cuisineId' | 'difficulty'
  label: string
  options: { value: string; label: string }[]
  allowEmpty?: boolean
}) {
  const { control } = useFormContext<RecipeFormValues>()
  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <TextField
          select
          label={label}
          fullWidth
          value={field.value}
          onChange={field.onChange}
          onBlur={field.onBlur}
          inputRef={field.ref}
          error={Boolean(fieldState.error)}
          helperText={fieldState.error?.message}
        >
          {allowEmpty && <MenuItem value="">—</MenuItem>}
          {options.map((o) => (
            <MenuItem key={o.value} value={o.value}>
              {o.label}
            </MenuItem>
          ))}
        </TextField>
      )}
    />
  )
}
