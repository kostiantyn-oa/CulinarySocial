import { useState, type FormEvent } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import TuneOutlined from '@mui/icons-material/TuneOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Drawer from '@mui/material/Drawer'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { assistantApi } from '../../api/assistant'
import { getErrorMessage } from '../../api/problem'
import { recipesApi } from '../../api/recipes'
import type { DescriptionFiltersDto } from '../../api/types'
import { plural } from '../../lib/plural'
import { RecipeCard } from '../recipes/RecipeCard'
import { ActiveFilters } from '../recipes/catalog/ActiveFilters'
import { FiltersPanel } from '../recipes/catalog/FiltersPanel'
import { EMPTY_FILTERS, countActive, parseFilters, toApiParams, toSearchParams, type CatalogFilters } from '../recipes/catalog/catalogFilters'
import { AnswerFeedback } from './AssistantAnswer'
import { AssistantError } from './AssistantError'
import { AssistantQuota } from './AssistantQuota'
import { keepOtherTab } from './leftoversUrl'
import { useAssistantRequest } from './useAssistantRequest'

const TEXT_MAX = 300
const EXAMPLES = ['Швидкий суп без молока', 'Веганський десерт до 45 хвилин', 'Щось святкове без горіхів']

const toFilters = (r: DescriptionFiltersDto): CatalogFilters => ({
  ...EMPTY_FILTERS,
  q: r.q ?? '',
  category: r.category ?? '',
  cuisine: r.cuisine ?? '',
  tag: r.tag ?? '',
  difficulty: r.difficulty ?? '',
  maxMinutes: r.maxMinutes,
  diet: r.diet,
  withoutAllergens: r.withoutAllergens,
  include: r.include,
  exclude: r.exclude,
})

const hasFilters = (f: CatalogFilters) => countActive(f) > 0 || f.q !== ''

/**
 * Пошук за описом: ШІ перетворює текст на фільтри каталогу, а рецепти знаходить звичайний SQL-пошук.
 * Фільтри живуть в URL: «Назад» із рецепта повертає той самий результат без нового запиту до ШІ.
 */
export function DescriptionSearch() {
  const [searchParams, setSearchParams] = useSearchParams()
  const description = searchParams.get('desc') ?? ''
  const filters = parseFilters(searchParams)
  const [text, setText] = useState(description)
  const [drawerOpen, setDrawerOpen] = useState(false)
  const request = useAssistantRequest(assistantApi.searchByDescription)

  const apply = (next: CatalogFilters, desc = description) => {
    const params = toSearchParams(next)
    params.set('tab', 'description')
    if (desc) params.set('desc', desc)
    setSearchParams(keepOtherTab(params, searchParams, 'description'))
  }

  const search = (raw: string) => {
    const value = raw.trim()
    if (!value) return
    setText(value)
    request.mutate(value, { onSuccess: (result) => apply(toFilters(result), value) })
  }

  const active = hasFilters(filters)
  const params = { ...toApiParams(filters), pageSize: 12 }
  const results = useQuery({
    queryKey: ['recipes', 'catalog', params],
    queryFn: ({ signal }) => recipesApi.catalog(params, signal),
    enabled: active,
    placeholderData: keepPreviousData,
  })
  const update = (patch: Partial<CatalogFilters>) => apply({ ...filters, page: 1, ...patch })
  const total = results.data?.totalCount ?? 0

  return (
    <Stack spacing={3}>
      <Stack
        component="form"
        spacing={1.5}
        noValidate
        sx={{ maxWidth: 640 }}
        onSubmit={(e: FormEvent) => {
          e.preventDefault()
          search(text)
        }}
      >
        <Typography color="textSecondary">Опишіть страву своїми словами. Помічник перетворить опис на фільтри й покаже рецепти кухарів сайту.</Typography>
        <TextField
          label="Що хочеться приготувати"
          multiline
          minRows={2}
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
              e.preventDefault()
              search(text)
            }
          }}
          slotProps={{ htmlInput: { maxLength: TEXT_MAX } }}
        />
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {EXAMPLES.map((e) => (
            <Chip key={e} label={e} variant="outlined" onClick={() => search(e)} disabled={request.isPending} />
          ))}
        </Stack>
        <Button type="submit" variant="contained" startIcon={<AutoAwesomeOutlined />} loading={request.isPending} loadingPosition="start" disabled={!text.trim()} sx={{ alignSelf: 'flex-start' }}>
          {request.isPending ? 'Шукаємо…' : 'Знайти рецепти'}
        </Button>
        <AssistantQuota />
      </Stack>

      {request.isError && <AssistantError error={request.error} />}
      {request.data && request.data.unknown.length > 0 && (
        <Alert severity="info">Немає в нашому довіднику: {request.data.unknown.join(', ')}. У пошуку їх не враховано.</Alert>
      )}
      {description && !active && !request.isPending && (
        <Alert severity="info">З опису не вдалося зрозуміти, що шукати. Назвіть страву, продукти, час або дієту.</Alert>
      )}

      {active && (
        <Stack spacing={2}>
          <Box>
            <Typography variant="body2" color="textSecondary" sx={{ mb: 1 }}>
              Фільтри з вашого опису — приберіть зайве або змініть:
            </Typography>
            <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
              {filters.q && <Chip size="small" label={`Пошук: ${filters.q}`} onDelete={() => update({ q: '' })} />}
              <ActiveFilters filters={filters} onChange={update} />
            </Stack>
            <Stack direction="row" spacing={1} useFlexGap sx={{ mt: 1, flexWrap: 'wrap' }}>
              <Button size="small" startIcon={<TuneOutlined />} onClick={() => setDrawerOpen(true)}>
                Змінити фільтри
              </Button>
              <Button size="small" component={RouterLink} to={`/recipes?${toSearchParams(filters)}`}>
                Відкрити в каталозі
              </Button>
            </Stack>
          </Box>

          {results.isPending && <CircularProgress aria-label="Пошук рецептів" />}
          {results.isError && <Alert severity="error">{getErrorMessage(results.error)}</Alert>}
          {results.data && (
            <>
              <Typography variant="body2" color="textSecondary" aria-live="polite">
                {total === 0
                  ? 'Таких рецептів на сайті поки немає. Приберіть один із фільтрів.'
                  : `Знайдено ${total} ${plural(total, ['рецепт', 'рецепти', 'рецептів'])}`}
              </Typography>
              <Grid container spacing={2} sx={{ opacity: results.isFetching ? 0.6 : 1 }}>
                {results.data.items.map((recipe) => (
                  <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
                    <RecipeCard recipe={recipe} />
                  </Grid>
                ))}
              </Grid>
              {total > results.data.items.length && (
                <Button variant="outlined" component={RouterLink} to={`/recipes?${toSearchParams(filters)}`} sx={{ alignSelf: 'center' }}>
                  Усі {total} — у каталозі
                </Button>
              )}
            </>
          )}
          {request.data && <AnswerFeedback key={request.data.meta.requestId} requestId={request.data.meta.requestId} />}
        </Stack>
      )}

      <Drawer anchor="right" open={drawerOpen} onClose={() => setDrawerOpen(false)} slotProps={{ paper: { sx: { width: { xs: '100%', sm: 380 } } } }}>
        <Box sx={{ p: 2.5, overflowY: 'auto', flexGrow: 1 }}>
          <Typography variant="h6" component="h2" gutterBottom>
            Фільтри
          </Typography>
          <FiltersPanel filters={filters} onChange={update} />
        </Box>
        <Box sx={{ p: 2, borderTop: 1, borderColor: 'divider' }}>
          <Button variant="contained" fullWidth onClick={() => setDrawerOpen(false)}>
            Показати{results.data ? `: ${total}` : ''}
          </Button>
        </Box>
      </Drawer>
    </Stack>
  )
}
