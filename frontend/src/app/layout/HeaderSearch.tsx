import { useState, type FormEvent } from 'react'
import Search from '@mui/icons-material/Search'
import InputAdornment from '@mui/material/InputAdornment'
import TextField from '@mui/material/TextField'
import { useNavigate } from 'react-router-dom'

/** Пошук у шапці: переходить у каталог з параметром ?q= (фільтри каталогу живуть в URL). */
export function HeaderSearch({ onSubmitted }: { onSubmitted?: () => void }) {
  const [query, setQuery] = useState('')
  const navigate = useNavigate()

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    const q = query.trim()
    navigate(q ? `/recipes?q=${encodeURIComponent(q)}` : '/recipes')
    onSubmitted?.()
  }

  return (
    <form role="search" onSubmit={handleSubmit} style={{ width: '100%' }}>
      <TextField
        fullWidth
        size="small"
        type="search"
        placeholder="Пошук рецептів, інгредієнтів, авторів"
        value={query}
        onChange={(e) => setQuery(e.target.value)}
        slotProps={{
          htmlInput: { 'aria-label': 'Пошук' },
          input: {
            startAdornment: (
              <InputAdornment position="start">
                <Search fontSize="small" />
              </InputAdornment>
            ),
          },
        }}
      />
    </form>
  )
}
