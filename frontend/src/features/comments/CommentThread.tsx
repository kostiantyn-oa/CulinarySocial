import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import { commentsApi } from '../../api/comments'
import type { CommentDto, CommentTarget } from '../../api/types'
import { plural } from '../../lib/plural'
import { CommentForm } from './CommentForm'
import { CommentItem } from './CommentItem'

/** Довші гілки згортаються, щоб одна розмова не займала всю сторінку */
const VISIBLE_REPLIES = 3

interface CommentThreadProps {
  root: CommentDto
  target: CommentTarget
  canModerate: boolean
  canReply: boolean
  requireUser: () => boolean
  onChanged: () => void
}

/** Гілка: корінь і відповіді з одним відступом (вкладеність в один рівень — специфікація). */
export function CommentThread({ root, target, canModerate, canReply, requireUser, onChanged }: CommentThreadProps) {
  const [replyTo, setReplyTo] = useState<CommentDto | null>(null)
  const [expanded, setExpanded] = useState(false)

  const hidden = expanded ? 0 : Math.max(0, root.replies.length - VISIBLE_REPLIES)
  const replies = hidden > 0 ? root.replies.slice(0, VISIBLE_REPLIES) : root.replies

  // На видалений корінь сервер відповідь не прийме — кнопку не показуємо
  const replyHandler = (comment: CommentDto) =>
    canReply && !root.isDeleted
      ? () => {
          if (requireUser()) setReplyTo(comment)
        }
      : undefined

  const itemProps = { canModerate, requireUser, onChanged }

  return (
    <Box sx={{ py: 2, borderBottom: 1, borderColor: 'divider' }}>
      <CommentItem comment={root} onReply={replyHandler(root)} {...itemProps} />

      {(replies.length > 0 || replyTo) && (
        <Stack spacing={2} sx={{ mt: 2, ml: { xs: 2, sm: 6.5 }, pl: { xs: 1.5, sm: 2 }, borderLeft: 2, borderColor: 'divider' }}>
          {replies.map((reply) => (
            <CommentItem key={reply.id} comment={reply} onReply={replyHandler(reply)} {...itemProps} />
          ))}
          {hidden > 0 && (
            <Button size="small" onClick={() => setExpanded(true)} sx={{ alignSelf: 'flex-start' }}>
              Показати ще {hidden} {plural(hidden, ['відповідь', 'відповіді', 'відповідей'])}
            </Button>
          )}
          {replyTo && (
            <CommentForm
              key={replyTo.id}
              label={`Відповідь${replyTo.author ? ` · ${replyTo.author.displayName}` : ''}`}
              submitLabel="Відповісти"
              // відповідь на відповідь лишається в тій самій гілці — «@ім'я» показує, кому вона
              mention={replyTo.parentId && replyTo.author ? `@${replyTo.author.userName} ` : ''}
              autoFocus
              onCancel={() => setReplyTo(null)}
              onSubmit={async (text) => {
                await commentsApi.create(target, text, replyTo.id)
                setExpanded(true) // нова відповідь — остання, її має бути видно
                setReplyTo(null)
                onChanged()
              }}
            />
          )}
        </Stack>
      )}
    </Box>
  )
}
