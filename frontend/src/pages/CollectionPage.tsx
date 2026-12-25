import { useState } from 'react'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useNavigate, useParams } from 'react-router-dom'
import { collectionsApi } from '../api/collections'
import { getErrorMessage, getProblem } from '../api/problem'
import { LoadError } from '../components/LoadError'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { useNotify } from '../components/notify/useNotify'
import { useAuth } from '../features/auth/useAuth'
import { CollectionDialog } from '../features/collections/CollectionDialog'
import { RecipeCard } from '../features/recipes/RecipeCard'
import { UserAvatar, UserName } from '../features/users/UserLabel'
import { plural } from '../lib/plural'

const PAGE_SIZE = 12

/** /collections/:id — публічну бачать усі, приватну — лише власник (він же редагує й прибирає рецепти). */
export default function CollectionPage() {
  const { id = '' } = useParams()
  // key: інша колекція — інша сторінка пагінації й закриті діалоги
  return <CollectionView key={id} id={id} />
}

function CollectionView({ id }: { id: string }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [busy, setBusy] = useState(false)

  const { data: collection, isPending, isError, error, refetch } = useQuery({
    queryKey: ['collections', 'detail', id, { page, user: user?.id ?? null }],
    queryFn: () => collectionsApi.get(id, page, PAGE_SIZE),
    placeholderData: keepPreviousData,
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })
  useDocumentTitle(collection?.name ?? (isError ? 'Колекцію не знайдено' : undefined))

  const pages = Math.max(1, Math.ceil((collection?.recipes.totalCount ?? 0) / PAGE_SIZE))
  // прибрали останній рецепт на останній сторінці
  if (collection && page > pages) setPage(pages)

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження колекції" />
      </Box>
    )
  }
  if (isError) {
    return (
      <LoadError
        error={error}
        notFoundTitle="Колекцію не знайдено"
        notFoundText="Можливо, вона приватна або її видалили."
        back={{ to: '/', label: 'На головну' }}
        onRetry={() => void refetch()}
      />
    )
  }

  /** Збереження змінилися — оновити колекції та кнопку «Зберегти» на сторінках рецептів. */
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['collections'] })
    void queryClient.invalidateQueries({ queryKey: ['recipes', 'detail'], refetchType: 'none' })
  }

  const run = async (action: () => Promise<unknown>, success: string) => {
    setBusy(true)
    try {
      await action()
      notify(success, { severity: 'success' })
      return true
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
      return false
    } finally {
      setBusy(false)
    }
  }

  const { recipes } = collection

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3} sx={{ alignItems: { sm: 'flex-start' } }}>
        {collection.cover && (
          <Box component="img" src={collection.cover.url} alt="" sx={{ width: { xs: '100%', sm: 240 }, aspectRatio: '16 / 9', objectFit: 'cover', borderRadius: 1 }} />
        )}
        <Stack spacing={1.5} sx={{ flexGrow: 1, minWidth: 0 }}>
          <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography variant="h4" component="h1" sx={{ overflowWrap: 'anywhere' }}>
              {collection.name}
            </Typography>
            {collection.isMine && <Chip size="small" variant="outlined" label={collection.isPublic ? 'Публічна' : 'Приватна'} />}
          </Stack>
          {collection.description && <Typography sx={{ whiteSpace: 'pre-line', maxWidth: 720 }}>{collection.description}</Typography>}
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <UserAvatar user={collection.owner} size={28} />
            <UserName user={collection.owner} />
            <Typography color="textSecondary">
              · {recipes.totalCount} {plural(recipes.totalCount, ['рецепт', 'рецепти', 'рецептів'])}
            </Typography>
          </Stack>
          {collection.isMine && (
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
              <Button variant="outlined" startIcon={<EditOutlined />} onClick={() => setEditing(true)}>
                Редагувати
              </Button>
              {!collection.isDefault && (
                <Button color="error" startIcon={<DeleteOutlined />} onClick={() => setConfirmDelete(true)}>
                  Видалити
                </Button>
              )}
            </Stack>
          )}
        </Stack>
      </Stack>

      {recipes.items.length === 0 ? (
        <Stack spacing={2} sx={{ alignItems: 'center', py: 4, textAlign: 'center' }}>
          <Typography color="textSecondary">
            {collection.isMine ? 'Тут поки порожньо. Натисніть «Зберегти» на сторінці рецепта, який сподобався.' : 'У колекції поки немає рецептів.'}
          </Typography>
          <Button variant="contained" component={RouterLink} to="/recipes">
            До каталогу
          </Button>
        </Stack>
      ) : (
        <Grid container spacing={2}>
          {recipes.items.map((recipe) => (
            <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
              <RecipeCard
                recipe={recipe}
                actions={
                  collection.isMine ? (
                    <Button
                      size="small"
                      disabled={busy}
                      aria-label={`Прибрати з колекції: ${recipe.title}`}
                      onClick={() =>
                        void run(() => collectionsApi.removeRecipe(collection.id, recipe.id), 'Рецепт прибрано з колекції.').then((ok) => {
                          if (ok) refresh()
                        })
                      }
                    >
                      Прибрати
                    </Button>
                  ) : undefined
                }
              />
            </Grid>
          ))}
        </Grid>
      )}

      {pages > 1 && <Pagination count={pages} page={page} onChange={(_, p) => setPage(p)} sx={{ alignSelf: 'center' }} />}

      {editing && (
        <CollectionDialog
          collection={collection}
          onClose={() => setEditing(false)}
          onSaved={() => {
            notify('Колекцію оновлено.', { severity: 'success' })
            refresh()
          }}
        />
      )}
      <ConfirmDialog
        open={confirmDelete}
        title="Видалити колекцію?"
        text={`«${collection.name}» зникне назавжди. Самі рецепти залишаться на сайті.`}
        confirmLabel="Видалити"
        busy={busy}
        onClose={() => setConfirmDelete(false)}
        onConfirm={() =>
          void run(() => collectionsApi.remove(collection.id), 'Колекцію видалено.').then((ok) => {
            if (!ok) return
            navigate('/collections', { replace: true })
            for (const key of ['mine', 'user']) void queryClient.invalidateQueries({ queryKey: ['collections', key] })
            // саму видалену колекцію не перезапитуємо — була б 404
            for (const key of ['collections', 'recipes']) {
              void queryClient.invalidateQueries({ queryKey: [key, 'detail'], refetchType: 'none' })
            }
          })
        }
      />
    </Stack>
  )
}
