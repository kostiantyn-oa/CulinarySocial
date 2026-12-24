import { useState } from 'react'
import Search from '@mui/icons-material/Search'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Autocomplete from '@mui/material/Autocomplete'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import InputAdornment from '@mui/material/InputAdornment'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { searchApi } from '../../api/search'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'

interface Suggestion {
  key: string
  group: 'Рецепти' | 'Автори'
  label: string
  hint?: string
  image: string | null
  isVerified?: boolean
  to: string
}

const MIN_LENGTH = 2

/** Пошук у шапці: підказки з рецептами й авторами; Enter — у каталог із ?q= (фільтри каталогу живуть в URL). */
export function HeaderSearch({ onSubmitted }: { onSubmitted?: () => void }) {
  const [query, setQuery] = useState('')
  const navigate = useNavigate()
  const debounced = useDebouncedValue(query.trim(), 250)

  const { data } = useQuery({
    queryKey: ['search', 'suggest', debounced],
    queryFn: ({ signal }) => searchApi.suggest(debounced, signal),
    enabled: debounced.length >= MIN_LENGTH,
    placeholderData: keepPreviousData,
  })

  const options: Suggestion[] =
    data && query.trim().length >= MIN_LENGTH
      ? [
          ...data.recipes.map((r) => ({ key: `r-${r.slug}`, group: 'Рецепти' as const, label: r.title, image: r.cover?.url ?? null, to: `/recipes/${r.slug}` })),
          ...data.authors.map((a) => ({
            key: `a-${a.id}`,
            group: 'Автори' as const,
            label: a.displayName,
            hint: `@${a.userName}`,
            image: a.avatarUrl,
            isVerified: a.isVerified,
            to: `/u/${a.userName}`,
          })),
        ]
      : []

  const go = (to: string) => {
    navigate(to)
    setQuery('')
    onSubmitted?.()
  }

  return (
    <Box role="search" sx={{ width: '100%' }}>
      <Autocomplete<Suggestion, false, true, true>
        freeSolo
        disableClearable
        fullWidth
        size="small"
        options={options}
        filterOptions={(x) => x} // відбирає бекенд
        groupBy={(o) => o.group}
        getOptionKey={(o) => (typeof o === 'string' ? o : o.key)}
        getOptionLabel={(o) => (typeof o === 'string' ? o : o.label)}
        value=""
        inputValue={query}
        slotProps={{ popper: { placement: 'bottom-start', sx: { minWidth: 320 } }, paper: { variant: 'outlined', sx: { mt: 0.5 } } }}
        onInputChange={(_, value, reason) => {
          if (reason === 'input' || reason === 'clear') setQuery(value)
        }}
        onChange={(_, value) => {
          if (typeof value !== 'string') go(value.to)
          else go(value.trim() ? `/recipes?q=${encodeURIComponent(value.trim())}` : '/recipes')
        }}
        renderOption={({ key, ...props }, o) => (
          <Box component="li" key={key} {...props} sx={{ gap: 1.5 }}>
            <Avatar variant="rounded" src={o.image ?? undefined} alt="" sx={{ width: 32, height: 32, fontSize: 14 }}>
              {o.label.charAt(0).toUpperCase()}
            </Avatar>
            <Box sx={{ minWidth: 0 }}>
              <Typography variant="body2" noWrap>
                {o.label} {o.isVerified && <VerifiedOutlined color="primary" sx={{ fontSize: 14, verticalAlign: 'text-bottom' }} titleAccess="Верифікований кухар" />}
              </Typography>
              {o.hint && (
                <Typography variant="caption" color="textSecondary" noWrap component="div">
                  {o.hint}
                </Typography>
              )}
            </Box>
          </Box>
        )}
        renderInput={(params) => (
          <TextField
            {...params}
            placeholder="Пошук рецептів, інгредієнтів, авторів"
            slotProps={{
              ...params.slotProps,
              htmlInput: { ...params.slotProps.htmlInput, 'aria-label': 'Пошук', maxLength: 100, type: 'search' },
              input: {
                ...params.slotProps.input,
                startAdornment: (
                  <InputAdornment position="start">
                    <Search fontSize="small" />
                  </InputAdornment>
                ),
              },
            }}
          />
        )}
      />
    </Box>
  )
}
