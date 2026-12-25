import { useState } from 'react'
import DoneAllOutlined from '@mui/icons-material/DoneAllOutlined'
import SettingsOutlined from '@mui/icons-material/SettingsOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import List from '@mui/material/List'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { notificationsApi } from '../api/notifications'
import { getErrorMessage } from '../api/problem'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useNotify } from '../components/notify/useNotify'
import { useAuth } from '../features/auth/useAuth'
import { NotificationRow } from '../features/notifications/NotificationRow'
import { POLL_INTERVAL, useUnreadCount } from '../features/notifications/useUnreadCount'

const PAGE_SIZE = 20

/** /notifications: «Усі» / «Непрочитані» (вкладка — в URL). Поки сторінка відкрита, список оновлюється разом із лічильником. */
export default function NotificationsPage() {
  const { user } = useAuth()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const [page, setPage] = useState(1)
  const unreadOnly = params.get('tab') === 'unread'
  const unread = useUnreadCount(user?.id)
  useDocumentTitle('Сповіщення')

  const { data, isPending, isError, error } = useQuery({
    queryKey: ['notifications', 'list', user?.id, unreadOnly, page],
    queryFn: () => notificationsApi.list({ unreadOnly, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
    staleTime: 0,
    refetchInterval: POLL_INTERVAL,
  })
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0
  if (data && page > Math.max(1, pages)) setPage(Math.max(1, pages)) // прочитали останнє на сторінці

  // Без аргументу — усі
  const read = useMutation({
    mutationFn: (id?: string) => (id ? notificationsApi.markRead(id) : notificationsApi.markAllRead()),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
    onError: (e) => notify(getErrorMessage(e), { severity: 'error' }),
  })

  return (
    <Stack spacing={3} sx={{ maxWidth: 860 }}>
      <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 1 }}>
        <Typography variant="h4" component="h1">
          Сповіщення
        </Typography>
        <Stack direction="row" useFlexGap sx={{ flexWrap: 'wrap', gap: 1 }}>
          <Button startIcon={<DoneAllOutlined />} disabled={unread === 0 || read.isPending} onClick={() => read.mutate(undefined)}>
            Позначити все прочитаним
          </Button>
          <Button component={RouterLink} to="/settings?tab=notifications" color="inherit" startIcon={<SettingsOutlined />}>
            Налаштувати
          </Button>
        </Stack>
      </Stack>

      <Tabs
        value={unreadOnly ? 'unread' : 'all'}
        onChange={(_, value: string) => {
          setPage(1)
          setParams(value === 'unread' ? { tab: value } : {}, { replace: true })
        }}
      >
        <Tab value="all" label="Усі" />
        <Tab value="unread" label={unread > 0 ? `Непрочитані (${unread})` : 'Непрочитані'} />
      </Tabs>

      {isPending && <CircularProgress aria-label="Завантаження сповіщень" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.items.length === 0 && (
        <Typography color="textSecondary">
          {unreadOnly
            ? 'Усе прочитано.'
            : "Сповіщень поки немає. Тут з'являться нові рецепти авторів, на яких ви підписані, відгуки, коментарі та відповіді вам."}
        </Typography>
      )}
      {data && data.items.length > 0 && (
        <List disablePadding sx={{ border: 1, borderColor: 'divider', borderRadius: 1, overflow: 'hidden', '& > li:last-of-type': { borderBottom: 0 } }}>
          {data.items.map((item) => (
            <NotificationRow key={item.id} item={item} onRead={(id) => read.mutate(id)} />
          ))}
        </List>
      )}
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center' }}>
          <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />
        </Box>
      )}
    </Stack>
  )
}
