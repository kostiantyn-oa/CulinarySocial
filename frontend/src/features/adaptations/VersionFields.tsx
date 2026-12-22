import TextField from '@mui/material/TextField'
import { VERSION_NOTES_MAX, VERSION_TITLE_MAX } from './versionDraft'
import type { VersionFieldErrors, VersionFieldValues } from './versionValidation'

interface VersionFieldsProps {
  values: VersionFieldValues
  onChange: (values: VersionFieldValues) => void
  errors: VersionFieldErrors
}

/** Назва, порції, нотатки — спільні для збереження й редагування версії. */
export function VersionFields({ values, onChange, errors }: VersionFieldsProps) {
  return (
    <>
      <TextField
        label="Назва версії"
        value={values.title}
        onChange={(e) => onChange({ ...values, title: e.target.value })}
        error={Boolean(errors.title)}
        helperText={errors.title ?? 'Наприклад: без горіхів'}
        slotProps={{ htmlInput: { maxLength: VERSION_TITLE_MAX } }}
      />
      <TextField
        label="Порцій"
        type="number"
        value={values.servings}
        onChange={(e) => onChange({ ...values, servings: e.target.value })}
        error={Boolean(errors.servings)}
        helperText={errors.servings}
        slotProps={{ htmlInput: { min: 1, max: 100, inputMode: 'numeric' } }}
      />
      <TextField
        label="Нотатки"
        multiline
        minRows={2}
        maxRows={8}
        value={values.notes}
        onChange={(e) => onChange({ ...values, notes: e.target.value })}
        error={Boolean(errors.notes)}
        helperText={errors.notes}
        slotProps={{ htmlInput: { maxLength: VERSION_NOTES_MAX } }}
      />
    </>
  )
}
