import { useEffect, useRef, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { useInfiniteQuery } from '@tanstack/react-query'
import { getErrorMessage } from '../../api/problem'
import type { PagedResult } from '../../api/types'

const PAGE_SIZE = 12

interface InfiniteGridProps<T> {
  queryKey: readonly unknown[]
  fetchPage: (page: number, pageSize: number) => Promise<PagedResult<T>>
  itemKey: (item: T) => string
  renderItem: (item: T) => ReactNode
  empty: ReactNode
}

/**
 * Нескінченне прокручування: наступна сторінка вантажиться, коли кнопка «Показати ще»
 * наближається до екрана. Кнопка справжня — працює з клавіатури й коли автозавантаження не спрацювало.
 */
export function InfiniteGrid<T>({ queryKey, fetchPage, itemKey, renderItem, empty }: InfiniteGridProps<T>) {
  const { data, isPending, isError, error, hasNextPage, isFetchingNextPage, isFetchNextPageError, fetchNextPage } = useInfiniteQuery({
    queryKey,
    queryFn: ({ pageParam }) => fetchPage(pageParam, PAGE_SIZE),
    initialPageParam: 1,
    getNextPageParam: (last) => (last.page * last.pageSize < last.totalCount ? last.page + 1 : undefined),
  })

  const moreRef = useRef<HTMLDivElement>(null)
  // після помилки не повторюємо автоматично — лише кнопкою, інакше запити підуть по колу
  const autoLoad = hasNextPage && !isFetchingNextPage && !isFetchNextPageError
  useEffect(() => {
    const element = moreRef.current
    if (!element || !autoLoad) return
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((e) => e.isIntersecting)) void fetchNextPage()
      },
      { rootMargin: '400px' },
    )
    observer.observe(element)
    return () => observer.disconnect()
  }, [autoLoad, fetchNextPage])

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження стрічки" />
      </Box>
    )
  }
  if (!data && isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  // Поки гортали, вгорі міг з'явитися новий запис — і останній з минулої сторінки прийшов ще раз
  const items = [...new Map(data.pages.flatMap((p) => p.items).map((item) => [itemKey(item), item])).values()]
  if (items.length === 0) return <>{empty}</>

  return (
    <Stack spacing={3}>
      <Grid container spacing={2}>
        {items.map((item) => (
          <Grid key={itemKey(item)} size={{ xs: 12, sm: 6, md: 4 }}>
            {renderItem(item)}
          </Grid>
        ))}
      </Grid>
      {isFetchNextPageError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {hasNextPage && (
        <Box ref={moreRef} sx={{ display: 'grid', placeItems: 'center' }}>
          <Button variant="outlined" onClick={() => void fetchNextPage()} disabled={isFetchingNextPage}>
            {isFetchingNextPage ? 'Завантаження…' : 'Показати ще'}
          </Button>
        </Box>
      )}
    </Stack>
  )
}
