import { useState } from 'react'
import EmojiEventsOutlined from '@mui/icons-material/EmojiEventsOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import ButtonBase from '@mui/material/ButtonBase'
import Chip from '@mui/material/Chip'
import Rating from '@mui/material/Rating'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { getErrorMessage } from '../../api/problem'
import { reviewsApi } from '../../api/reviews'
import type { AuthorSummaryDto, ReviewDto } from '../../api/types'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { useNotify } from '../../components/notify/useNotify'
import { formatDate } from '../../lib/date'
import { DELETED_USER } from '../users/labels'
import { UserAvatar, UserName } from '../users/UserLabel'
import { PhotoViewer } from './PhotoViewer'
import { ReviewForm } from './ReviewForm'
import { REPLY_TEXT_MAX } from './reviewLabels'

interface ReviewCardProps {
  review: ReviewDto
  /** Автор рецепта: «Відповісти» і «Вибір автора» */
  isRecipeAuthor?: boolean
  /** Модератор: може видалити чужий відгук */
  canModerate?: boolean
  /** Без кнопок (вкладка профілю) */
  readOnly?: boolean
  /** Ім'я автора рецепта — для підпису відповіді */
  recipeAuthor?: AuthorSummaryDto
  /** Після будь-якої зміни — оновити списки й рейтинг */
  onChanged?: () => void
}

export function ReviewCard({ review, isRecipeAuthor = false, canModerate = false, readOnly = false, recipeAuthor, onChanged }: ReviewCardProps) {
  const notify = useNotify()
  const [editing, setEditing] = useState(false)
  const [replying, setReplying] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [busy, setBusy] = useState(false)
  const [viewerIndex, setViewerIndex] = useState<number | null>(null)

  const run = async (action: () => Promise<unknown>, success?: string) => {
    setBusy(true)
    try {
      await action()
      if (success) notify(success, { severity: 'success' })
      onChanged?.()
      return true
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
      return false
    } finally {
      setBusy(false)
    }
  }

  if (editing) {
    return (
      <Box sx={{ py: 2, borderBottom: 1, borderColor: 'divider' }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          Редагування відгуку
        </Typography>
        <ReviewForm
          recipeId={review.recipeId}
          review={review}
          onCancel={() => setEditing(false)}
          onSaved={() => {
            setEditing(false)
            notify('Відгук оновлено.', { severity: 'success' })
            onChanged?.()
          }}
        />
      </Box>
    )
  }

  const canDelete = review.isMine || canModerate

  return (
    <Box component="article" sx={{ py: 2, borderBottom: 1, borderColor: 'divider' }}>
      <Stack direction="row" spacing={1.5} sx={{ alignItems: 'flex-start' }}>
        <UserAvatar user={review.author} />
        <Box sx={{ flexGrow: 1, minWidth: 0 }}>
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <UserName user={review.author} />
            {review.isMine && <Chip size="small" label="Ваш відгук" variant="outlined" />}
            {review.isAuthorsChoice && <Chip size="small" color="warning" icon={<EmojiEventsOutlined />} label="Вибір автора" />}
            {review.adaptationTitle && (
              <Chip size="small" color="success" variant="outlined" label={`Адаптовано: ${review.adaptationTitle}`} sx={{ maxWidth: '100%' }} />
            )}
          </Stack>
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center', mt: 0.25 }}>
            <Rating value={review.rating} readOnly size="small" aria-label={`Оцінка ${review.rating} з 5`} />
            <Typography variant="body2" color="textSecondary">
              {formatDate(review.createdAt)}
            </Typography>
          </Stack>

          <Typography sx={{ mt: 1, whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{review.text}</Typography>

          {review.photos.length > 0 && (
            <Stack direction="row" spacing={1} sx={{ mt: 1.5, overflowX: 'auto', pb: 0.5 }}>
              {review.photos.map((photo, index) => (
                <ButtonBase key={photo.id} onClick={() => setViewerIndex(index)} aria-label={`Відкрити фото ${index + 1}`} sx={{ flexShrink: 0, borderRadius: 1, overflow: 'hidden' }}>
                  <Box component="img" src={photo.url} alt="" loading="lazy" sx={{ display: 'block', width: 96, height: 96, objectFit: 'cover' }} />
                </ButtonBase>
              ))}
            </Stack>
          )}

          {review.authorReply && !replying && (
            <Box sx={{ mt: 1.5, pl: 2, borderLeft: 3, borderColor: 'primary.main' }}>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                Відповідь автора{recipeAuthor ? ` · ${recipeAuthor.displayName}` : ''}
              </Typography>
              <Typography variant="body2" sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>
                {review.authorReply}
              </Typography>
            </Box>
          )}

          {replying && (
            <ReplyForm
              initial={review.authorReply ?? ''}
              busy={busy}
              onCancel={() => setReplying(false)}
              onSubmit={async (text) => {
                if (await run(() => reviewsApi.reply(review.id, text), 'Відповідь опубліковано.')) setReplying(false)
              }}
            />
          )}

          {!readOnly && !replying && (review.isMine || isRecipeAuthor || canDelete) && (
            <Stack direction="row" spacing={0.5} useFlexGap sx={{ mt: 1, flexWrap: 'wrap', ml: -1 }}>
              {review.isMine && (
                <Button size="small" onClick={() => setEditing(true)} disabled={busy}>
                  Редагувати
                </Button>
              )}
              {isRecipeAuthor && (
                <>
                  <Button size="small" onClick={() => setReplying(true)} disabled={busy}>
                    {review.authorReply ? 'Змінити відповідь' : 'Відповісти'}
                  </Button>
                  <Button
                    size="small"
                    onClick={() =>
                      void run(
                        () => reviewsApi.setAuthorsChoice(review.id, !review.isAuthorsChoice),
                        review.isAuthorsChoice ? 'Позначку знято.' : 'Відгук позначено як «Вибір автора».',
                      )
                    }
                    disabled={busy}
                  >
                    {review.isAuthorsChoice ? 'Зняти «Вибір автора»' : 'Вибір автора'}
                  </Button>
                </>
              )}
              {canDelete && (
                <Button size="small" color="error" onClick={() => setConfirmDelete(true)} disabled={busy}>
                  Видалити
                </Button>
              )}
            </Stack>
          )}
        </Box>
      </Stack>

      <PhotoViewer
        photos={review.photos.map((photo) => ({ photo, caption: review.author?.displayName ?? DELETED_USER }))}
        index={viewerIndex}
        onIndexChange={setViewerIndex}
      />
      <ConfirmDialog
        open={confirmDelete}
        title="Видалити відгук?"
        text={review.isMine ? 'Оцінка більше не враховуватиметься в рейтингу рецепта.' : 'Відгук зникне для всіх користувачів.'}
        confirmLabel="Видалити"
        busy={busy}
        onClose={() => setConfirmDelete(false)}
        onConfirm={() => {
          void run(() => reviewsApi.remove(review.id), 'Відгук видалено.').then(() => setConfirmDelete(false))
        }}
      />
    </Box>
  )
}

interface ReplyFormProps {
  initial: string
  busy: boolean
  onSubmit: (text: string) => Promise<void>
  onCancel: () => void
}

/** Відповідь автора — одна на відгук; повторно її можна лише виправити. */
function ReplyForm({ initial, busy, onSubmit, onCancel }: ReplyFormProps) {
  const [text, setText] = useState(initial)
  const [error, setError] = useState<string | null>(null)

  return (
    <Stack
      component="form"
      spacing={1}
      sx={{ mt: 1.5 }}
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        if (!text.trim()) {
          setError('Напишіть відповідь.')
          return
        }
        void onSubmit(text.trim())
      }}
    >
      {!initial && <Alert severity="info">Відповісти на відгук можна один раз — потім відповідь можна лише виправити.</Alert>}
      <TextField
        label="Відповідь автора"
        multiline
        minRows={2}
        value={text}
        autoFocus
        onChange={(e) => {
          setText(e.target.value)
          setError(null)
        }}
        error={Boolean(error)}
        helperText={error ?? `${text.length} / ${REPLY_TEXT_MAX}`}
        slotProps={{ htmlInput: { maxLength: REPLY_TEXT_MAX } }}
      />
      <Stack direction="row" spacing={1}>
        <Button type="submit" variant="contained" size="small" disabled={busy}>
          Опублікувати
        </Button>
        <Button size="small" onClick={onCancel} disabled={busy}>
          Скасувати
        </Button>
      </Stack>
    </Stack>
  )
}
