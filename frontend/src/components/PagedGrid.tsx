import { useState, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { getErrorMessage } from '../api/problem'
import type { PagedResult } from '../api/types'

const PAGE_SIZE = 12

interface PagedGridProps<T> {
  queryKey: readonly unknown[]
  load: (params: { page: number; pageSize: number }) => Promise<PagedResult<T>>
  renderItem: (item: T) => ReactNode
  emptyText: string
}

/** Сітка карток зі сторінками для вкладок профілю та «Моїх колекцій» (номер сторінки — не в URL). */
export function PagedGrid<T extends { id: string }>({ queryKey, load, renderItem, emptyText }: PagedGridProps<T>) {
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: [...queryKey, page],
    queryFn: () => load({ page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  })

  if (isPending) return <CircularProgress aria-label="Завантаження" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  if (data.items.length === 0) return <Typography color="textSecondary">{emptyText}</Typography>

  const pages = Math.ceil(data.totalCount / PAGE_SIZE)
  return (
    <Box sx={{ opacity: isFetching ? 0.6 : 1 }}>
      <Grid container spacing={2}>
        {data.items.map((item) => (
          <Grid key={item.id} size={{ xs: 12, sm: 6, md: 4 }}>
            {renderItem(item)}
          </Grid>
        ))}
      </Grid>
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
          <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />
        </Box>
      )}
    </Box>
  )
}
