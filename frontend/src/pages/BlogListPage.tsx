import EditOutlined from '@mui/icons-material/EditOutlined'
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
import { postsApi } from '../api/posts'
import { getErrorMessage } from '../api/problem'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { TagFilter } from '../components/TagFilter'
import { hasRole, useCurrentUser } from '../features/auth/useCurrentUser'
import { PostCard } from '../features/blog/PostCard'

const PAGE_SIZE = 12

/** /blog — стрічка постів кухарів; тег і сторінка — в URL. */
export default function BlogListPage() {
  useDocumentTitle('Блог')
  const user = useCurrentUser()
  const [params, setParams] = useSearchParams()
  const tag = params.get('tag') ?? undefined
  const page = Math.max(1, Number(params.get('page')) || 1)

  const tags = useQuery({ queryKey: ['posts', 'tags'], queryFn: postsApi.tags, staleTime: 5 * 60_000 })
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['posts', 'list', { tag, page }],
    queryFn: () => postsApi.list({ tag, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  })
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}>
        <div>
          <Typography variant="h4" component="h1">
            Блог
          </Typography>
          <Typography color="textSecondary">Історії, техніки й поради від кухарів</Typography>
        </div>
        {hasRole(user, 'Chef') && (
          <Button variant="contained" startIcon={<EditOutlined />} component={RouterLink} to="/blog/new">
            Написати пост
          </Button>
        )}
      </Stack>

      <TagFilter tags={tags.data ?? []} selected={tag} onSelect={(slug) => setParams(slug ? { tag: slug } : {})} />

      {isPending && <CircularProgress aria-label="Завантаження постів" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.items.length === 0 && <Typography color="textSecondary">{tag ? 'За цим тегом постів немає.' : 'Кухарі ще нічого не написали — зазирніть трохи згодом.'}</Typography>}
      {data && data.items.length > 0 && (
        <Grid container spacing={2} sx={{ opacity: isFetching ? 0.6 : 1 }}>
          {data.items.map((post) => (
            <Grid key={post.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <PostCard post={post} />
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
