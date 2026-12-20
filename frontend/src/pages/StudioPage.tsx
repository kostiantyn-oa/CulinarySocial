import AddOutlined from '@mui/icons-material/AddOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { getErrorMessage } from '../api/problem'
import { studioApi } from '../api/studio'
import type { RecipeStatus, StudioRecipesDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { RecipeCard } from '../features/recipes/RecipeCard'
import { STATUS_LABELS } from '../features/recipes/labels'

const PAGE_SIZE = 12

const TABS: { value: RecipeStatus | 'all'; label: string; count: keyof StudioRecipesDto['counts'] }[] = [
  { value: 'all', label: 'Усі', count: 'all' },
  { value: 'Draft', label: 'Чернетки', count: 'draft' },
  { value: 'Published', label: 'Опубліковані', count: 'published' },
  { value: 'Hidden', label: 'Приховані', count: 'hidden' },
]

const isStatus = (value: string | null): value is RecipeStatus => value === 'Draft' || value === 'Published' || value === 'Hidden'

/**
 * Студія → «Мої рецепти». Вкладка й сторінка — в URL (?status=Draft&page=2): посилання можна зберегти,
 * кнопка «Назад» повертає туди ж. Блог, сети меню й статистика для кухарів — етап 8.
 */
export default function StudioPage() {
  useDocumentTitle('Студія')
  const [params, setParams] = useSearchParams()
  const statusParam = params.get('status')
  const status = isStatus(statusParam) ? statusParam : undefined
  const page = Math.max(1, Number(params.get('page')) || 1)

  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['studio', 'recipes', status ?? 'all', page],
    queryFn: () => studioApi.recipes({ status, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
    staleTime: 0, // після редагування список має бути свіжим
  })

  const setTab = (value: RecipeStatus | 'all') => setParams(value === 'all' ? {} : { status: value })
  const setPage = (value: number) => {
    const next = new URLSearchParams(params)
    if (value === 1) next.delete('page')
    else next.set('page', String(value))
    setParams(next)
  }

  const pages = data ? Math.ceil(data.recipes.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}>
        <div>
          <Typography variant="h4" component="h1">
            Студія
          </Typography>
          <Typography color="text.secondary">Мої рецепти</Typography>
        </div>
        <Button variant="contained" startIcon={<AddOutlined />} component={RouterLink} to="/recipes/new">
          Новий рецепт
        </Button>
      </Stack>

      <Tabs value={status ?? 'all'} onChange={(_, value: RecipeStatus | 'all') => setTab(value)} variant="scrollable" allowScrollButtonsMobile>
        {TABS.map((tab) => (
          <Tab key={tab.value} value={tab.value} label={data ? `${tab.label} (${data.counts[tab.count]})` : tab.label} />
        ))}
      </Tabs>

      {isPending ? (
        <Box sx={{ display: 'grid', placeItems: 'center', py: 6 }}>
          <CircularProgress aria-label="Завантаження" />
        </Box>
      ) : isError ? (
        <Alert severity="error">{getErrorMessage(error)}</Alert>
      ) : data.recipes.items.length === 0 ? (
        <EmptyState status={status} />
      ) : (
        <Box sx={{ opacity: isFetching ? 0.6 : 1, transition: 'opacity 150ms' }}>
          <Grid container spacing={2}>
            {data.recipes.items.map((recipe) => (
              <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
                <RecipeCard
                  recipe={recipe}
                  href={`/recipes/${recipe.id}/edit`}
                  showAuthor={false}
                  badge={
                    <Chip
                      size="small"
                      label={STATUS_LABELS[recipe.status]}
                      color={recipe.status === 'Published' ? 'primary' : recipe.status === 'Hidden' ? 'warning' : 'default'}
                      variant={recipe.status === 'Draft' ? 'outlined' : 'filled'}
                    />
                  }
                  actions={
                    <>
                      <Button size="small" startIcon={<EditOutlined />} component={RouterLink} to={`/recipes/${recipe.id}/edit`}>
                        Редагувати
                      </Button>
                      <Button size="small" startIcon={<VisibilityOutlined />} component={RouterLink} to={`/recipes/${recipe.slug}`}>
                        {recipe.status === 'Published' ? 'Відкрити' : 'Перегляд'}
                      </Button>
                      <Typography variant="caption" color="text.secondary" sx={{ ml: 'auto', pr: 1 }}>
                        {new Date(recipe.updatedAt).toLocaleDateString('uk-UA')}
                      </Typography>
                    </>
                  }
                />
              </Grid>
            ))}
          </Grid>

          {pages > 1 && (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
              <Pagination count={pages} page={page} onChange={(_, value) => setPage(value)} />
            </Box>
          )}
        </Box>
      )}
    </Stack>
  )
}

function EmptyState({ status }: { status: RecipeStatus | undefined }) {
  const text =
    status === 'Draft'
      ? 'Чернеток немає. Чернетка з\'являється, щойно ви почнете новий рецепт.'
      : status === 'Published'
        ? 'Ще немає опублікованих рецептів.'
        : status === 'Hidden'
          ? 'Прихованих рецептів немає — і це добре.'
          : 'У вас ще немає рецептів. Почніть з першого!'

  return (
    <Stack spacing={2} sx={{ alignItems: 'center', py: 6, textAlign: 'center' }}>
      <Typography color="text.secondary">{text}</Typography>
      {status !== 'Hidden' && (
        <Button variant="outlined" startIcon={<AddOutlined />} component={RouterLink} to="/recipes/new">
          Створити рецепт
        </Button>
      )}
    </Stack>
  )
}
