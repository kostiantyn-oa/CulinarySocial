import DoneOutlined from '@mui/icons-material/DoneOutlined'
import ShieldOutlined from '@mui/icons-material/ShieldOutlined'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import IconButton from '@mui/material/IconButton'
import ListItem from '@mui/material/ListItem'
import ListItemButton from '@mui/material/ListItemButton'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { NotificationDto } from '../../api/types'
import { formatDateTime } from '../../lib/date'
import { UserAvatar } from '../users/UserLabel'
import { describeNotification } from './notificationView'

interface NotificationRowProps {
  item: NotificationDto
  onRead: (id: string) => void
}

/** Рядок списку: клік відкриває подію й позначає її прочитаною; галочка — лише позначає. */
export function NotificationRow({ item, onRead }: NotificationRowProps) {
  const { who, text, link } = describeNotification(item)

  const content = (
    <>
      {who === null ? (
        <Avatar variant="rounded" sx={{ width: 40, height: 40 }}>
          <ShieldOutlined />
        </Avatar>
      ) : (
        <UserAvatar user={item.actor} />
      )}
      <Box sx={{ minWidth: 0, flexGrow: 1 }}>
        <Typography sx={{ overflowWrap: 'anywhere' }}>
          {!item.isRead && (
            // лише для програм читання з екрана: колір рядка вони не бачать
            <Box component="span" sx={{ position: 'absolute', width: '1px', height: '1px', overflow: 'hidden', clipPath: 'inset(50%)', whiteSpace: 'nowrap' }}>
              Непрочитане.{' '}
            </Box>
          )}
          {who !== null && (
            <Box component="span" sx={{ fontWeight: 600 }}>
              {who}
            </Box>
          )}
          {text}
        </Typography>
        {item.text && (
          <Typography
            variant="body2"
            color="textSecondary"
            sx={{
              overflowWrap: 'anywhere',
              // пояснення модератора показуємо повністю, цитату коментаря — два рядки
              ...(who !== null && { display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }),
            }}
          >
            {item.text}
          </Typography>
        )}
        <Typography variant="caption" color="textSecondary">
          {formatDateTime(item.createdAt)}
        </Typography>
      </Box>
    </>
  )

  const rowSx = { gap: 1.5, alignItems: 'flex-start', py: 1.5, pr: item.isRead ? 2 : 7 }
  return (
    <ListItem
      disablePadding
      divider
      sx={{ bgcolor: item.isRead ? undefined : 'action.hover' }}
      secondaryAction={
        item.isRead ? undefined : (
          <Tooltip title="Позначити прочитаним">
            <IconButton edge="end" aria-label="Позначити прочитаним" onClick={() => onRead(item.id)}>
              <DoneOutlined />
            </IconButton>
          </Tooltip>
        )
      }
    >
      {link ? (
        <ListItemButton component={RouterLink} to={link} onClick={() => !item.isRead && onRead(item.id)} sx={rowSx}>
          {content}
        </ListItemButton>
      ) : (
        <Box sx={{ display: 'flex', width: '100%', px: 2, ...rowSx }}>{content}</Box>
      )}
    </ListItem>
  )
}
