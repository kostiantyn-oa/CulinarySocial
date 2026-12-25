import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import MenuItem from '@mui/material/MenuItem'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import type { AdminUserDto, AdminUserFilter } from '../../api/types'
import { formatDate, formatDateTime } from '../../lib/date'
import { plural } from '../../lib/plural'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { UserSanctionsDialog } from '../moderation/UserSanctionsDialog'
import { UserAvatar, UserName } from '../users/UserLabel'
import { ROLE_LABELS, USER_FILTERS } from './adminLabels'
import { RolesDialog } from './RolesDialog'

/** Користувачі: пошук за ім'ям, @username чи email, ролі, блокування. */
export function AdminUsers() {
  const [text, setText] = useState('')
  const [filter, setFilter] = useState<AdminUserFilter>('All')
  const [page, setPage] = useState(1)
  const q = useDebouncedValue(text.trim(), 300)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['admin', 'users', q, filter, page],
    queryFn: () => adminApi.users({ q, filter, page }),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const pages = data ? Math.ceil(data.totalCount / data.pageSize) : 0

  return (
    <Stack spacing={2}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField
          label="Ім'я, @username або email"
          type="search"
          size="small"
          value={text}
          onChange={(e) => {
            setText(e.target.value)
            setPage(1)
          }}
          sx={{ flex: 1, maxWidth: { sm: 420 } }}
        />
        <TextField
          select
          label="Показати"
          size="small"
          value={filter}
          onChange={(e) => {
            setFilter(e.target.value as AdminUserFilter)
            setPage(1)
          }}
          sx={{ minWidth: 200 }}
        >
          {(Object.keys(USER_FILTERS) as AdminUserFilter[]).map((value) => (
            <MenuItem key={value} value={value}>
              {USER_FILTERS[value]}
            </MenuItem>
          ))}
        </TextField>
      </Stack>
      {isPending && <CircularProgress aria-label="Завантаження користувачів" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && (
        <Stack sx={{ opacity: isFetching ? 0.6 : 1 }}>
          <Typography variant="body2" color="textSecondary">
            {data.totalCount > 0 ? `Знайдено: ${data.totalCount}` : 'Нікого не знайдено.'}
          </Typography>
          {data.items.map((item) => (
            <UserRow key={item.user.id} item={item} />
          ))}
        </Stack>
      )}
      {pages > 1 && <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />}
    </Stack>
  )
}

function UserRow({ item }: { item: AdminUserDto }) {
  const [dialog, setDialog] = useState<'roles' | 'sanctions' | null>(null)
  return (
    <Stack direction="row" spacing={2} sx={{ py: 2, borderBottom: 1, borderColor: 'divider' }}>
      <UserAvatar user={item.user} />
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={1} sx={{ flex: 1, minWidth: 0, justifyContent: 'space-between' }}>
        <Stack spacing={0.5} sx={{ minWidth: 0 }}>
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <UserName user={item.user} />
            <Typography variant="body2" color="textSecondary" sx={{ overflowWrap: 'anywhere' }}>
              @{item.user.userName}
            </Typography>
            {item.isMe && <Chip size="small" label="Це ви" variant="outlined" />}
            {item.roles.map((role) => (
              <Chip key={role} size="small" label={ROLE_LABELS[role]} />
            ))}
            {item.isBlocked && <Chip size="small" color="error" label={item.blockedUntil ? `Заблоковано до ${formatDateTime(item.blockedUntil)}` : 'Заблоковано'} />}
            {item.isDeactivated && <Chip size="small" color="warning" label="Акаунт видалено" />}
          </Stack>
          <Typography variant="body2" color="textSecondary" sx={{ overflowWrap: 'anywhere' }}>
            {item.email}
            {!item.emailConfirmed && ' (не підтверджено)'}
          </Typography>
          <Typography variant="body2" color="textSecondary">
            На сайті з {formatDate(item.createdAt)} · {item.recipesCount} {plural(item.recipesCount, ['рецепт', 'рецепти', 'рецептів'])}
          </Typography>
        </Stack>
        {!item.isDeactivated && (
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center', flexShrink: 0, alignSelf: { md: 'center' } }}>
            <Button size="small" variant="outlined" onClick={() => setDialog('roles')}>
              Ролі
            </Button>
            {!item.isMe && (
              <Button size="small" variant="outlined" onClick={() => setDialog('sanctions')}>
                Санкції
              </Button>
            )}
          </Stack>
        )}
      </Stack>
      {dialog === 'roles' && <RolesDialog item={item} onClose={() => setDialog(null)} />}
      {dialog === 'sanctions' && <UserSanctionsDialog userId={item.user.id} onClose={() => setDialog(null)} />}
    </Stack>
  )
}
