import type { ReactNode } from 'react'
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
import type { ContentStatus, PagedResult, StatusCountsDto } from '../../api/types'
import { StatusChip } from './StatusChip'
import { StatusTabs } from './StatusTabs'
import { useStudioParams } from './useStudioParams'

const PAGE_SIZE = 12

export interface StudioCardProps {
  href: string
  badge: ReactNode
  actions: ReactNode
}

interface StudioContentListProps<T> {
  /** «posts», «menus» — частина ключа кешу */
  name: string
  /** /blog, /menus */
  basePath: string
  load: (params: { status?: ContentStatus; page: number; pageSize: number }) => Promise<{ list: PagedResult<T>; counts: StatusCountsDto }>
  renderCard: (item: T, props: StudioCardProps) => ReactNode
  emptyText: string
}

/** Розділ Студії для кухарів (пости, сети меню): вкладки статусів, картки з діями, сторінки. */
export function StudioContentList<T extends { id: string; slug: string; status: ContentStatus }>({
  name,
  basePath,
  load,
  renderCard,
  emptyText,
}: StudioContentListProps<T>) {
  const { status, page, setStatus, setPage } = useStudioParams()
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['studio', name, status ?? 'all', page],
    queryFn: () => load({ status, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const pages = data ? Math.ceil(data.list.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <StatusTabs status={status} counts={data?.counts} onChange={setStatus} />

      {isPending && <CircularProgress aria-label="Завантаження" sx={{ alignSelf: 'center' }} />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.list.items.length === 0 && (
        <Typography color="textSecondary" sx={{ py: 6, textAlign: 'center' }}>
          {status ? 'Тут порожньо.' : emptyText}
        </Typography>
      )}
      {data && data.list.items.length > 0 && (
        <Grid container spacing={2} sx={{ opacity: isFetching ? 0.6 : 1, transition: 'opacity 150ms' }}>
          {data.list.items.map((item) => (
            <Grid key={item.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
              {renderCard(item, {
                href: `${basePath}/${item.id}/edit`,
                badge: <StatusChip status={item.status} />,
                actions: (
                  <>
                    <Button size="small" startIcon={<EditOutlined />} component={RouterLink} to={`${basePath}/${item.id}/edit`}>
                      Редагувати
                    </Button>
                    <Button size="small" startIcon={<VisibilityOutlined />} component={RouterLink} to={`${basePath}/${item.slug}`}>
                      {item.status === 'Published' ? 'Відкрити' : 'Перегляд'}
                    </Button>
                  </>
                ),
              })}
            </Grid>
          ))}
        </Grid>
      )}
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center' }}>
          <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />
        </Box>
      )}
    </Stack>
  )
}
