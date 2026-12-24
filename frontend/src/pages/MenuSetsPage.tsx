import AddOutlined from '@mui/icons-material/AddOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { menusApi } from '../api/menus'
import { getErrorMessage } from '../api/problem'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { TagFilter } from '../components/TagFilter'
import { hasRole, useCurrentUser } from '../features/auth/useCurrentUser'
import { MenuCard } from '../features/menus/MenuCard'

const PAGE_SIZE = 12

/** /menus — каталог сетів меню; тег події і сторінка — в URL. */
export default function MenuSetsPage() {
  useDocumentTitle('Сети меню')
  const user = useCurrentUser()
  const [params, setParams] = useSearchParams()
  const tag = params.get('tag') ?? undefined
  const page = Math.max(1, Number(params.get('page')) || 1)

  const tags = useQuery({ queryKey: ['menus', 'tags'], queryFn: menusApi.tags, staleTime: 5 * 60_000 })
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['menus', 'list', { tag, page }],
    queryFn: () => menusApi.list({ tag, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  })
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}>
        <div>
          <Typography variant="h4" component="h1">
            Сети меню
          </Typography>
          <Typography color="textSecondary">Готові меню від кухарів: на свято, вечерю чи цілий тиждень</Typography>
        </div>
        {hasRole(user, 'Chef') && (
          <Button variant="contained" startIcon={<AddOutlined />} component={RouterLink} to="/menus/new">
            Скласти сет
          </Button>
        )}
      </Stack>

      <TagFilter tags={tags.data ?? []} selected={tag} onSelect={(slug) => setParams(slug ? { tag: slug } : {})} />

      {isPending && <CircularProgress aria-label="Завантаження сетів" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.items.length === 0 && <Typography color="textSecondary">{tag ? 'За цим тегом сетів немає.' : 'Кухарі ще не склали жодного сету — зазирніть трохи згодом.'}</Typography>}
      {data && data.items.length > 0 && (
        <Grid container spacing={2} sx={{ opacity: isFetching ? 0.6 : 1 }}>
          {data.items.map((menu) => (
            <Grid key={menu.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <MenuCard menu={menu} />
            </Grid>
          ))}
        </Grid>
      )}
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center' }}>
          <Pagination
            count={pages}
            page={Math.min(page, pages)}
            onChange={(_, value) => {
              const next = new URLSearchParams(params)
              next.set('page', String(value))
              setParams(next)
            }}
          />
        </Box>
      )}
    </Stack>
  )
}
