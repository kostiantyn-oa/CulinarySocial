import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Alert from '@mui/material/Alert'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import Link from '@mui/material/Link'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { usersApi } from '../../api/users'
import { FollowButton } from './FollowButton'

const PAGE_SIZE = 20

/** Список підписників або підписок з кнопкою «Підписатися» біля кожного. */
export function FollowList({ userName, direction }: { userName: string; direction: 'followers' | 'following' }) {
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error } = useQuery({
    queryKey: ['users', userName, direction, page],
    queryFn: () => (direction === 'followers' ? usersApi.followers(userName, page) : usersApi.following(userName, page)),
    placeholderData: keepPreviousData,
  })

  if (isPending) return <CircularProgress aria-label="Завантаження" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  if (data.items.length === 0) {
    return <Typography color="text.secondary">{direction === 'followers' ? 'Ще немає підписників.' : 'Ще ні на кого не підписаний.'}</Typography>
  }

  const pages = Math.ceil(data.totalCount / PAGE_SIZE)

  return (
    <Stack spacing={1} sx={{ maxWidth: 640 }}>
      {data.items.map((person) => (
        <Stack key={person.id} direction="row" spacing={1.5} sx={{ alignItems: 'center', py: 1, borderBottom: 1, borderColor: 'divider' }}>
          <Avatar variant="rounded" src={person.avatarUrl ?? undefined} alt="">
            {person.displayName.charAt(0).toUpperCase()}
          </Avatar>
          <Box sx={{ flexGrow: 1, minWidth: 0 }}>
            <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
              <Link component={RouterLink} to={`/u/${person.userName}`} underline="hover" color="inherit" sx={{ fontWeight: 600 }} noWrap>
                {person.displayName}
              </Link>
              {person.isVerified && <VerifiedOutlined sx={{ fontSize: 16 }} color="primary" aria-label="Верифікований кухар" />}
            </Stack>
            <Typography variant="body2" color="text.secondary" noWrap>
              @{person.userName}
            </Typography>
          </Box>
          <FollowButton userId={person.id} isFollowing={person.isFollowedByMe} size="small" />
        </Stack>
      ))}
      {pages > 1 && <Pagination count={pages} page={page} onChange={(_, p) => setPage(p)} sx={{ alignSelf: 'center', pt: 1 }} />}
    </Stack>
  )
}
