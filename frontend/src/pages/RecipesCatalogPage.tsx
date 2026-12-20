import { useEffect, useState } from 'react'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import TuneOutlined from '@mui/icons-material/TuneOutlined'
import Alert from '@mui/material/Alert'
import Badge from '@mui/material/Badge'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Drawer from '@mui/material/Drawer'
import Grid from '@mui/material/Grid'
import InputAdornment from '@mui/material/InputAdornment'
import MenuItem from '@mui/material/MenuItem'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { getErrorMessage } from '../api/problem'
import { recipesApi } from '../api/recipes'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { RecipeCard } from '../features/recipes/RecipeCard'
import { ActiveFilters } from '../features/recipes/catalog/ActiveFilters'
import {
  countActive,
  EMPTY_FILTERS,
  PAGE_SIZE,
  parseFilters,
  SORT_OPTIONS,
  toApiParams,
  toSearchParams,
  type CatalogFilters,
  type RecipeSort,
} from '../features/recipes/catalog/catalogFilters'
import { FiltersPanel } from '../features/recipes/catalog/FiltersPanel'
import { useDebouncedValue } from '../hooks/useDebouncedValue'

/** 1 рецепт, 2 рецепти, 5 рецептів */
const recipesWord = (n: number) => {
  const mod10 = n % 10
  const mod100 = n % 100
  if (mod10 === 1 && mod100 !== 11) return 'рецепт'
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return 'рецепти'
  return 'рецептів'
}

/** Каталог /recipes: пошук (pg_trgm на бекенді), фільтри, сортування, пагінація — усе в URL. */
export default function RecipesCatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const filters = parseFilters(searchParams)
  const [drawerOpen, setDrawerOpen] = useState(false)

  useDocumentTitle(filters.q ? `Пошук: ${filters.q}` : 'Рецепти')

  /** Будь-яка зміна фільтра повертає на першу сторінку. */
  const update = (patch: Partial<CatalogFilters>, options?: { replace?: boolean }) => {
    setSearchParams(toSearchParams({ ...filters, page: 1, ...patch }), options)
  }

  // Поле пошуку: друкуємо локально, в URL — після паузи (і без нового запису в історії на кожну літеру)
  const [text, setText] = useState(filters.q)
  const debouncedText = useDebouncedValue(text, 400)
  useEffect(() => {
    if (debouncedText.trim() !== filters.q) update({ q: debouncedText.trim() }, { replace: true })
    // eslint-disable-next-line react-hooks/exhaustive-deps -- реагуємо лише на введений текст
  }, [debouncedText])
  // Пошук із шапки змінює URL — підтягуємо значення в поле
  const [lastUrlQ, setLastUrlQ] = useState(filters.q)
  if (filters.q !== lastUrlQ) {
    setLastUrlQ(filters.q)
    if (filters.q !== text.trim()) setText(filters.q)
  }

  const apiParams = toApiParams(filters)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['recipes', 'catalog', apiParams],
    queryFn: ({ signal }) => recipesApi.catalog(apiParams, signal),
    placeholderData: keepPreviousData,
  })

  const activeCount = countActive(filters)
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0
  const sort: RecipeSort = filters.sort || (filters.q ? 'Relevance' : 'Newest')

  const panel = <FiltersPanel filters={filters} onChange={(patch) => update(patch)} />

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Рецепти
      </Typography>

      <Grid container spacing={3}>
        <Grid size={{ md: 4, lg: 3 }} sx={{ display: { xs: 'none', md: 'block' } }}>
          <Box component="aside" aria-label="Фільтри" sx={{ position: 'sticky', top: 88, maxHeight: 'calc(100vh - 104px)', overflowY: 'auto', pr: 1, pt: 1 }}>
            {panel}
          </Box>
        </Grid>

        <Grid size={{ xs: 12, md: 8, lg: 9 }}>
          <Stack spacing={2}>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
              <TextField
                type="search"
                size="small"
                fullWidth
                placeholder="Назва, опис або інгредієнт: «борщ», «гарбуз»…"
                value={text}
                onChange={(e) => setText(e.target.value)}
                slotProps={{
                  htmlInput: { 'aria-label': 'Пошук рецептів', maxLength: 100 },
                  input: { startAdornment: <InputAdornment position="start"><SearchOutlined fontSize="small" /></InputAdornment> },
                }}
              />
              <Stack direction="row" spacing={1.5}>
                <TextField
                  select
                  size="small"
                  label="Сортування"
                  value={sort}
                  onChange={(e) => update({ sort: e.target.value as RecipeSort })}
                  sx={{ minWidth: 190, flexGrow: 1 }}
                >
                  {SORT_OPTIONS.filter((o) => o.value !== 'Relevance' || filters.q).map((o) => (
                    <MenuItem key={o.value} value={o.value}>
                      {o.label}
                    </MenuItem>
                  ))}
                </TextField>
                <Badge badgeContent={activeCount} color="primary" sx={{ display: { md: 'none' } }}>
                  <Button variant="outlined" startIcon={<TuneOutlined />} onClick={() => setDrawerOpen(true)}>
                    Фільтри
                  </Button>
                </Badge>
              </Stack>
            </Stack>

            <ActiveFilters filters={filters} onChange={(patch) => update(patch)} />

            {data && (
              <Typography variant="body2" color="text.secondary" aria-live="polite">
                {data.totalCount === 0 ? 'Нічого не знайдено' : `Знайдено ${data.totalCount} ${recipesWord(data.totalCount)}`}
              </Typography>
            )}

            {isPending ? (
              <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
                <CircularProgress aria-label="Завантаження" />
              </Box>
            ) : isError ? (
              <Alert severity="error">{getErrorMessage(error)}</Alert>
            ) : data.items.length === 0 ? (
              <Stack spacing={2} sx={{ alignItems: 'center', py: 6, textAlign: 'center' }}>
                <Typography color="text.secondary">
                  Спробуйте інший запит або приберіть частину фільтрів.
                </Typography>
                {(activeCount > 0 || filters.q) && (
                  <Button variant="outlined" onClick={() => { setText(''); setSearchParams(toSearchParams(EMPTY_FILTERS)) }}>
                    Скинути пошук і фільтри
                  </Button>
                )}
              </Stack>
            ) : (
              <Box sx={{ opacity: isFetching ? 0.6 : 1, transition: 'opacity 150ms' }}>
                <Grid container spacing={2}>
                  {data.items.map((recipe) => (
                    <Grid key={recipe.id} size={{ xs: 12, sm: 6, lg: 4 }}>
                      <RecipeCard recipe={recipe} />
                    </Grid>
                  ))}
                </Grid>
                {pages > 1 && (
                  <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
                    <Pagination
                      count={pages}
                      page={Math.min(filters.page, pages)}
                      onChange={(_, page) => {
                        setSearchParams(toSearchParams({ ...filters, page }))
                        window.scrollTo({ top: 0, behavior: 'smooth' })
                      }}
                    />
                  </Box>
                )}
              </Box>
            )}
          </Stack>
        </Grid>
      </Grid>

      <Drawer anchor="bottom" open={drawerOpen} onClose={() => setDrawerOpen(false)} slotProps={{ paper: { sx: { maxHeight: '85vh' } } }}>
        <Box sx={{ p: 2, overflowY: 'auto' }}>
          <Typography variant="h6" gutterBottom>
            Фільтри
          </Typography>
          {panel}
        </Box>
        <Box sx={{ p: 2, borderTop: 1, borderColor: 'divider' }}>
          <Button variant="contained" fullWidth onClick={() => setDrawerOpen(false)}>
            {data ? `Показати ${data.totalCount} ${recipesWord(data.totalCount)}` : 'Показати'}
          </Button>
        </Box>
      </Drawer>
    </Stack>
  )
}
