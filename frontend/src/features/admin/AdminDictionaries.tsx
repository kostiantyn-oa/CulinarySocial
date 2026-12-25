import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import { useSearchParams } from 'react-router-dom'
import { AdminIngredients } from './AdminIngredients'
import { DICTIONARY_LABELS, type DictionaryTab } from './adminLabels'
import { DictionaryTable } from './DictionaryTable'

/** Довідники; вибраний — в URL (?dict=units). */
export function AdminDictionaries() {
  const [params, setParams] = useSearchParams()
  const requested = params.get('dict')
  const dict: DictionaryTab = requested && requested in DICTIONARY_LABELS ? (requested as DictionaryTab) : 'ingredients'

  return (
    <Stack spacing={3}>
      <TextField
        select
        label="Довідник"
        value={dict}
        onChange={(e) => setParams({ tab: 'dictionaries', dict: e.target.value }, { replace: true })}
        sx={{ maxWidth: 320 }}
      >
        {(Object.keys(DICTIONARY_LABELS) as DictionaryTab[]).map((value) => (
          <MenuItem key={value} value={value}>
            {DICTIONARY_LABELS[value]}
          </MenuItem>
        ))}
      </TextField>
      {dict === 'ingredients' ? <AdminIngredients /> : <DictionaryTable key={dict} type={dict} />}
    </Stack>
  )
}
