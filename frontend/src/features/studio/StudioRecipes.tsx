import AddOutlined from '@mui/icons-material/AddOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import VisibilityOutlined from '@mui/icons-material/VisibilityOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { studioApi } from '../../api/studio'
import type { RecipeStatus } from '../../api/types'
import { RecipeCard } from '../recipes/RecipeCard'
import { StatusChip } from './StatusChip'
import { StatusTabs } from './StatusTabs'
import { useStudioParams } from './useStudioParams'

const PAGE_SIZE = 12

/** Студія → «Рецепти»: власні рецепти всіх статусів. */
export function StudioRecipes() {
  const { status, page, setStatus, setPage } = useStudioParams()

  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['studio', 'recipes', status ?? 'all', page],
    queryFn: () => studioApi.recipes({ status, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
    staleTime: 0, // після редагування список має бути свіжим
  })

  const pages = data ? Math.ceil(data.recipes.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <StatusTabs status={status} counts={data?.counts} onChange={setStatus} />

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
                  badge={<StatusChip status={recipe.status} />}
                  actions={
                    <>
                      <Button size="small" startIcon={<EditOutlined />} component={RouterLink} to={`/recipes/${recipe.id}/edit`}>
                        Редагувати
                      </Button>
                      <Button size="small" startIcon={<VisibilityOutlined />} component={RouterLink} to={`/recipes/${recipe.slug}`}>
                        {recipe.status === 'Published' ? 'Відкрити' : 'Перегляд'}
                      </Button>
                      <Typography variant="caption" color="textSecondary" sx={{ ml: 'auto', pr: 1 }}>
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
      <Typography color="textSecondary">{text}</Typography>
      {status !== 'Hidden' && (
        <Button variant="outlined" startIcon={<AddOutlined />} component={RouterLink} to="/recipes/new">
          Створити рецепт
        </Button>
      )}
    </Stack>
  )
}
