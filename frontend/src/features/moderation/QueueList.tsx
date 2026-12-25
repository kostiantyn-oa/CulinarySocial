import { useState, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import CircularProgress from '@mui/material/CircularProgress'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { getErrorMessage } from '../../api/problem'
import type { PagedResult } from '../../api/types'

interface QueueListProps<T> {
  queryKey: unknown[]
  fetchPage: (page: number) => Promise<PagedResult<T>>
  empty: string
  itemKey: (item: T) => string
  renderItem: (item: T) => ReactNode
  spacing?: number
}

/** Сторінка черги модератора: завантаження, помилка, порожньо, пагінація — однаково для всіх вкладок. */
export function QueueList<T>({ queryKey, fetchPage, empty, itemKey, renderItem, spacing = 2 }: QueueListProps<T>) {
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error } = useQuery({
    queryKey: ['moderation', ...queryKey, page],
    queryFn: () => fetchPage(page),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const pages = data ? Math.ceil(data.totalCount / data.pageSize) : 0
  if (data && page > Math.max(1, pages)) setPage(Math.max(1, pages)) // розглянули останнє на сторінці

  return (
    <Stack spacing={spacing}>
      {isPending && <CircularProgress aria-label="Завантаження" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.items.length === 0 && <Typography color="textSecondary">{empty}</Typography>}
      {data?.items.map((item) => <div key={itemKey(item)}>{renderItem(item)}</div>)}
      {pages > 1 && <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />}
    </Stack>
  )
}
