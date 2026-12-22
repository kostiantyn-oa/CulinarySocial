import { useState } from 'react'
import AddCircleOutlined from '@mui/icons-material/AddCircleOutlined'
import Autocomplete from '@mui/material/Autocomplete'
import Box from '@mui/material/Box'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { dictionariesApi } from '../../api/dictionaries'
import { getErrorMessage } from '../../api/problem'
import type { IngredientDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { useAuth } from '../auth/useAuth'

/** Пункт «Запропонувати новий інгредієнт» у кінці списку. */
interface SuggestOption {
  kind: 'suggest'
  name: string
}
type Option = IngredientDto | SuggestOption

const isSuggest = (option: Option): option is SuggestOption => 'kind' in option

interface IngredientAutocompleteProps {
  value: IngredientDto | null
  onChange: (value: IngredientDto | null) => void
  label?: string
  error?: boolean
  helperText?: string
  /** Пункт «Запропонувати новий» (у фільтрах каталогу не потрібен) */
  allowSuggest?: boolean
  size?: 'small' | 'medium'
}

/**
 * Автодоповнення інгредієнтів: пошук на сервері (назва + синоніми) з паузою 250 мс.
 * Якщо інгредієнта немає — авторизований користувач може запропонувати новий (піде на модерацію).
 */
export function IngredientAutocomplete({
  value,
  onChange,
  label = 'Інгредієнт',
  error,
  helperText,
  allowSuggest = true,
  size = 'medium',
}: IngredientAutocompleteProps) {
  const { user } = useAuth()
  const notify = useNotify()
  const [input, setInput] = useState('')
  const [suggesting, setSuggesting] = useState(false)
  const q = useDebouncedValue(input.trim(), 250)

  const { data = [], isFetching } = useQuery({
    queryKey: ['ingredients', 'search', q, user?.id ?? null],
    queryFn: ({ signal }) => dictionariesApi.searchIngredients(q, 10, signal),
    enabled: q.length > 0,
    placeholderData: keepPreviousData, // старі результати не зникають, поки вантажаться нові
    staleTime: 60_000,
  })

  const hasExactMatch = data.some((i) => i.name.toLowerCase() === q.toLowerCase())
  const options: Option[] =
    allowSuggest && user && q.length >= 2 && !hasExactMatch && !isFetching ? [...data, { kind: 'suggest', name: q }] : data

  const suggest = async (name: string) => {
    setSuggesting(true)
    try {
      const result = await dictionariesApi.suggestIngredient(name)
      onChange(result.ingredient)
      notify(
        result.alreadyExists
          ? `«${result.ingredient.name}» уже є в довіднику — обрано його.`
          : `«${result.ingredient.name}» надіслано на модерацію. Його вже можна додати в рецепт.`,
        { severity: result.alreadyExists ? 'info' : 'success' },
      )
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setSuggesting(false)
    }
  }

  return (
    <Autocomplete<Option, false, false, false>
      value={value}
      options={options}
      loading={isFetching || suggesting}
      filterOptions={(x) => x} // фільтрує сервер
      inputValue={input}
      // Після вибору поле порожніє (додавання в список, де value завжди null). Якщо ж value стало
      // обраним інгредієнтом, MUI сам підставить його назву наступним викликом із reason 'reset'
      onInputChange={(_, newInput, reason) => setInput(reason === 'selectOption' ? '' : newInput)}
      onChange={(_, option) => {
        if (option && isSuggest(option)) void suggest(option.name)
        else onChange(option)
      }}
      getOptionLabel={(option) => (isSuggest(option) ? option.name : option.name)}
      isOptionEqualToValue={(a, b) => !isSuggest(a) && !isSuggest(b) && a.id === b.id}
      noOptionsText={q.length === 0 ? 'Почніть вводити назву' : 'Нічого не знайдено'}
      loadingText="Пошук…"
      renderOption={(props, option) => {
        const { key, ...rest } = props
        if (isSuggest(option)) {
          return (
            <Box component="li" key={key} {...rest} sx={{ gap: 1, color: 'text.secondary' }}>
              <AddCircleOutlined fontSize="small" />
              Запропонувати «{option.name}»
            </Box>
          )
        }
        return (
          <Box component="li" key={key} {...rest} sx={{ display: 'flex', gap: 1, alignItems: 'baseline' }}>
            <span>{option.name}</span>
            {option.matchedSynonym && (
              <Typography component="span" variant="body2" color="textSecondary">
                ({option.matchedSynonym})
              </Typography>
            )}
            {option.status === 'Pending' && <Chip size="small" variant="outlined" label="на модерації" />}
          </Box>
        )
      }}
      size={size}
      renderInput={(params) => (
        <TextField
          {...params}
          label={label}
          error={error}
          helperText={helperText}
          slotProps={{
            ...params.slotProps,
            input: {
              ...params.slotProps.input,
              endAdornment: (
                <>
                  {(isFetching || suggesting) && <CircularProgress color="inherit" size={18} />}
                  {params.slotProps.input.endAdornment}
                </>
              ),
            },
          }}
        />
      )}
    />
  )
}
