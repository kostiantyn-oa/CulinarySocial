import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Avatar from '@mui/material/Avatar'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { AuthorSummaryDto } from '../../api/types'
import { DELETED_USER } from './labels'

/** Аватар автора відгуку чи коментаря; null — акаунт видалено. */
export function UserAvatar({ user, size = 40 }: { user: AuthorSummaryDto | null; size?: number }) {
  return (
    <Avatar variant="rounded" src={user?.avatarUrl ?? undefined} alt="" sx={{ width: size, height: size, fontSize: size / 2 }}>
      {user ? user.displayName.charAt(0).toUpperCase() : '?'}
    </Avatar>
  )
}

/** Ім'я з посиланням на профіль і бейджем верифікації; для видаленого акаунта — без посилання. */
export function UserName({ user }: { user: AuthorSummaryDto | null }) {
  if (!user) {
    return (
      <Typography color="text.secondary" sx={{ fontWeight: 600 }}>
        {DELETED_USER}
      </Typography>
    )
  }
  return (
    <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', minWidth: 0 }}>
      <Link component={RouterLink} to={`/u/${user.userName}`} underline="hover" color="inherit" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
        {user.displayName}
      </Link>
      {user.isVerified && <VerifiedOutlined sx={{ fontSize: 16 }} color="primary" aria-label="Верифікований кухар" />}
    </Stack>
  )
}
