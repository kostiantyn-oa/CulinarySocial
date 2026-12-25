import { useState } from 'react'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import FavoriteOutlined from '@mui/icons-material/FavoriteOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { commentsApi } from '../../api/comments'
import { getErrorMessage } from '../../api/problem'
import type { CommentDto } from '../../api/types'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { useNotify } from '../../components/notify/useNotify'
import { formatDateTime } from '../../lib/date'
import { ReportActions } from '../moderation/ReportActions'
import { UserAvatar, UserName } from '../users/UserLabel'
import { CommentForm } from './CommentForm'

interface CommentItemProps {
  comment: CommentDto
  /** Немає — відповісти не можна (гілку видалено або email не підтверджено) */
  onReply?: () => void
  /** Гостя веде на вхід; повертає false, якщо дію треба зупинити */
  requireUser: () => boolean
  onChanged: () => void
}

/** Один коментар (корінь або відповідь): текст, лайк, відповісти, редагувати, видалити. */
export function CommentItem({ comment, onReply, requireUser, onChanged }: CommentItemProps) {
  const notify = useNotify()
  const [editing, setEditing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [deleting, setDeleting] = useState(false)

  if (comment.isDeleted || comment.isHidden) {
    return (
      <Typography color="textSecondary" sx={{ fontStyle: 'italic', py: 1 }}>
        {comment.isHidden && !comment.isDeleted ? 'Коментар приховано модерацією' : 'Коментар видалено'}
      </Typography>
    )
  }

  const remove = async () => {
    setDeleting(true)
    try {
      await commentsApi.remove(comment.id)
      notify('Коментар видалено.', { severity: 'success' })
      setConfirmDelete(false)
      onChanged()
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setDeleting(false)
    }
  }

  return (
    <Stack direction="row" spacing={1.5} component="article" sx={{ alignItems: 'flex-start' }}>
      <UserAvatar user={comment.author} size={comment.parentId ? 32 : 40} />
      <Box sx={{ flexGrow: 1, minWidth: 0 }}>
        <Stack direction="row" useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap', columnGap: 1 }}>
          <UserName user={comment.author} />
          {comment.isByContentAuthor && <Chip size="small" color="primary" label="Автор" />}
          <Typography variant="body2" color="textSecondary">
            {formatDateTime(comment.createdAt)}
            {comment.isEdited && ' · змінено'}
          </Typography>
        </Stack>

        {editing ? (
          <Box sx={{ mt: 1 }}>
            <CommentForm
              label="Редагування коментаря"
              submitLabel="Зберегти"
              initial={comment.text ?? ''}
              autoFocus
              onCancel={() => setEditing(false)}
              onSubmit={async (text) => {
                await commentsApi.update(comment.id, text)
                setEditing(false)
                onChanged()
              }}
            />
          </Box>
        ) : (
          <>
            <Typography sx={{ mt: 0.5, whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{comment.text}</Typography>
            <Stack direction="row" spacing={0.5} useFlexGap sx={{ mt: 0.5, ml: -1, flexWrap: 'wrap' }}>
              <CommentLikeButton comment={comment} requireUser={requireUser} />
              {onReply && (
                <Button size="small" onClick={onReply}>
                  Відповісти
                </Button>
              )}
              {comment.isMine && (
                <Button size="small" onClick={() => setEditing(true)}>
                  Редагувати
                </Button>
              )}
              {comment.isMine && (
                <Button size="small" color="error" onClick={() => setConfirmDelete(true)}>
                  Видалити
                </Button>
              )}
              <ReportActions type="Comment" id={comment.id} isOwn={comment.isMine} compact onModerated={onChanged} />
            </Stack>
          </>
        )}
      </Box>

      <ConfirmDialog
        open={confirmDelete}
        title="Видалити коментар?"
        text={comment.replies.length > 0 ? 'Відповіді залишаться, а замість тексту буде «Коментар видалено».' : 'Повернути коментар не вийде.'}
        confirmLabel="Видалити"
        busy={deleting}
        onClose={() => setConfirmDelete(false)}
        onConfirm={() => void remove()}
      />
    </Stack>
  )
}

/** Лайк коментаря — оптимістично, як і лайк рецепта. */
function CommentLikeButton({ comment, requireUser }: { comment: CommentDto; requireUser: () => boolean }) {
  const notify = useNotify()
  const [state, setState] = useState({ isLiked: comment.isLikedByMe, likesCount: comment.likesCount })
  const [busy, setBusy] = useState(false)

  // список перезавантажився — підхоплюємо значення сервера
  const [source, setSource] = useState(comment)
  if (source !== comment) {
    setSource(comment)
    setState({ isLiked: comment.isLikedByMe, likesCount: comment.likesCount })
  }

  const toggle = async () => {
    if (!requireUser()) return
    const previous = state
    const next = !state.isLiked
    setState({ isLiked: next, likesCount: Math.max(0, state.likesCount + (next ? 1 : -1)) })
    setBusy(true)
    try {
      setState(await (next ? commentsApi.like(comment.id) : commentsApi.unlike(comment.id)))
    } catch (e) {
      setState(previous)
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Button
      size="small"
      color={state.isLiked ? 'error' : 'inherit'}
      startIcon={state.isLiked ? <FavoriteOutlined /> : <FavoriteBorderOutlined />}
      onClick={() => void toggle()}
      disabled={busy}
      aria-pressed={state.isLiked}
      aria-label={`Подобається: ${state.likesCount}`}
      sx={{ minWidth: 0 }}
    >
      {state.likesCount}
    </Button>
  )
}
