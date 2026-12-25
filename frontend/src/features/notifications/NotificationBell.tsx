import NotificationsOutlined from '@mui/icons-material/NotificationsOutlined'
import Badge from '@mui/material/Badge'
import IconButton from '@mui/material/IconButton'
import Tooltip from '@mui/material/Tooltip'
import { Link as RouterLink } from 'react-router-dom'
import { plural } from '../../lib/plural'
import { useUnreadCount } from './useUnreadCount'

/** Дзвіночок у шапці з лічильником непрочитаних. */
export function NotificationBell({ userId }: { userId: string }) {
  const count = useUnreadCount(userId)
  const label = count > 0 ? `Сповіщення: ${count} ${plural(count, ['непрочитане', 'непрочитані', 'непрочитаних'])}` : 'Сповіщення'

  return (
    <Tooltip title={label}>
      <IconButton component={RouterLink} to="/notifications" aria-label={label}>
        <Badge badgeContent={count} color="primary" max={99}>
          <NotificationsOutlined />
        </Badge>
      </IconButton>
    </Tooltip>
  )
}
