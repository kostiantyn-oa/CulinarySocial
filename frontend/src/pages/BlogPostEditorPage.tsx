import { lazy, Suspense, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Controller, useForm } from 'react-hook-form'
import { Link as RouterLink, useLocation, useNavigate, useParams } from 'react-router-dom'
import { postsApi } from '../api/posts'
import { getErrorMessage, getProblem } from '../api/problem'
import type { BlogPostEditorDto, MediaRef, SavePostRequest } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { muiField } from '../components/form/muiField'
import { useNotify } from '../components/notify/useNotify'
import { HiddenNotice } from '../features/moderation/HiddenNotice'
import { ContentSidebar } from '../features/editor/ContentSidebar'
import { LeaveEditorDialog } from '../features/editor/LeaveEditorDialog'
import { TagsField } from '../features/editor/TagsField'
import { useDraftSaver } from '../features/editor/useDraftSaver'
import { ImageUpload } from '../features/media/ImageUpload'

const ArticleEditor = lazy(() => import('../features/blog/editor/ArticleEditor'))

const TITLE_MAX = 150
const MAX_TAGS = 5

interface PostFormValues {
  title: string
  cover: MediaRef | null
  tagIds: string[]
  contentHtml: string
}

const toRequest = (values: PostFormValues): SavePostRequest => ({
  title: values.title,
  coverId: values.cover?.id ?? null,
  contentHtml: values.contentHtml || null,
  tagIds: values.tagIds,
})

const editorQueryKey = (id: string) => ['posts', 'edit', id] as const

/** /blog/new і /blog/:id/edit — лише кухарі. Зберігається так само, як рецепт (useDraftSaver). */
export default function BlogPostEditorPage() {
  const { id } = useParams()
  const location = useLocation()
  const sessionKey = (location.state as { editorSession?: string } | null)?.editorSession ?? location.key

  const query = useQuery({
    queryKey: editorQueryKey(id ?? 'new'),
    queryFn: () => postsApi.getForEdit(id!),
    enabled: Boolean(id),
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    retry: false,
  })

  if (id && query.isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження поста" />
      </Box>
    )
  }
  if (id && query.isError) {
    const status = getProblem(query.error)?.status
    return (
      <Alert severity="error" action={<Button component={RouterLink} to="/studio?section=blog">До студії</Button>}>
        {status === 404 ? 'Пост не знайдено.' : status === 403 ? 'Редагувати пост може лише його автор.' : getErrorMessage(query.error)}
      </Alert>
    )
  }
  return <PostEditor key={sessionKey} initial={query.data ?? null} sessionKey={sessionKey} />
}

function PostEditor({ initial, sessionKey }: { initial: BlogPostEditorDto | null; sessionKey: string }) {
  const navigate = useNavigate()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [publishing, setPublishing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  const form = useForm<PostFormValues>({
    defaultValues: { title: initial?.title ?? '', cover: initial?.cover ?? null, tagIds: initial?.tagIds ?? [], contentHtml: initial?.contentHtml ?? '' },
  })
  const {
    register,
    control,
    formState: { errors },
  } = form

  const { server, setServer, state, dirty, dirtyRef, save, markClean } = useDraftSaver<PostFormValues, BlogPostEditorDto>({
    form,
    initial,
    sessionKey,
    editPath: (dto) => `/blog/${dto.id}/edit`,
    canSave: (values, mode) => {
      if (values.title.trim() !== '') return true
      if (mode === 'manual') form.setError('title', { type: 'required', message: 'Вкажіть назву поста.' }, { shouldFocus: true })
      return false
    },
    persist: (values, current) => (current ? postsApi.update(current.id, toRequest(values)) : postsApi.create(toRequest(values))),
    showErrors: (serverErrors) => {
      let general: string | undefined
      const fields: Record<string, keyof PostFormValues> = { title: 'title', coverId: 'cover', tagIds: 'tagIds', contentHtml: 'contentHtml' }
      for (const [key, [message]] of Object.entries(serverErrors)) {
        const field = fields[key.replace(/^post\.?/, '')]
        if (field) form.setError(field, { type: 'server', message })
        else general ??= message
      }
      return general
    },
    onServer: (dto) => {
      queryClient.setQueryData(editorQueryKey(dto.id), dto)
      for (const key of ['detail', 'list', 'tags']) void queryClient.invalidateQueries({ queryKey: ['posts', key] })
      void queryClient.invalidateQueries({ queryKey: ['studio'] })
    },
  })

  useDocumentTitle(server ? `Редагування: ${server.title}` : 'Новий пост')

  const saveManually = async () => {
    if (await save('manual')) notify('Збережено.', { severity: 'success' })
  }

  const publish = async () => {
    const dto = dirtyRef.current || !server ? await save('manual') : server
    if (!dto) return
    setPublishing(true)
    try {
      const published = await postsApi.publish(dto.id)
      setServer(published)
      notify('Пост опубліковано!', { severity: 'success', action: { label: 'Відкрити', onClick: () => navigate(`/blog/${published.slug}`) } })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error', autoHideDuration: null })
    } finally {
      setPublishing(false)
    }
  }

  const remove = async () => {
    if (!server) return
    try {
      await postsApi.remove(server.id)
      markClean() // щоб не спрацювало попередження про незбережені зміни
      for (const key of ['posts', 'studio']) void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
      notify('Пост видалено.', { severity: 'success' })
      navigate('/studio?section=blog', { replace: true })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error' })
    } finally {
      setConfirmDelete(false)
    }
  }

  return (
    <>
      <Box
        component="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          void saveManually()
        }}
        onKeyDown={(e) => {
          if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
            e.preventDefault()
            void saveManually()
          }
        }}
      >
        <Typography variant="h4" component="h1" gutterBottom>
          {server ? 'Редагування поста' : 'Новий пост'}
        </Typography>
        {server?.status === 'Hidden' && (
          <Box sx={{ mb: 3 }}>
            <HiddenNotice type="Post" id={server.id} isOwner />
          </Box>
        )}
        <Grid container spacing={3}>
          <Grid size={{ xs: 12, md: 4, lg: 3 }} sx={{ order: { md: 2 } }}>
            <ContentSidebar
              server={server}
              publicPath="/blog"
              publishedName="Опублікований пост"
              deleteLabel="Видалити пост"
              summary={server ? `${server.readingMinutes} хв читання` : undefined}
              state={state}
              dirty={dirty}
              publishing={publishing}
              onSave={() => void saveManually()}
              onPublish={() => void publish()}
              onDelete={() => setConfirmDelete(true)}
            />
          </Grid>
          <Grid size={{ xs: 12, md: 8, lg: 9 }}>
            <Stack spacing={3}>
              <TextField label="Назва" required fullWidth {...muiField(register('title', { onChange: () => form.clearErrors('title') }), errors.title)} slotProps={{ htmlInput: { maxLength: TITLE_MAX } }} />
              <Controller
                control={control}
                name="cover"
                render={({ field, fieldState }) => (
                  <Stack spacing={0.5}>
                    <ImageUpload label="Обкладинка" value={field.value} onChange={field.onChange} deleteOnRemove={false} />
                    {fieldState.error && <Typography variant="caption" color="error">{fieldState.error.message}</Typography>}
                  </Stack>
                )}
              />
              <Controller
                control={control}
                name="tagIds"
                render={({ field, fieldState }) => <TagsField value={field.value} onChange={field.onChange} max={MAX_TAGS} error={fieldState.error?.message} />}
              />
              <Controller
                control={control}
                name="contentHtml"
                render={({ field, fieldState }) => (
                  <Stack spacing={1}>
                    <Suspense fallback={<Skeleton variant="rounded" height={620} />}>
                      <ArticleEditor
                        value={field.value}
                        onChange={field.onChange}
                        onBlur={field.onBlur}
                        images={server?.images ?? []}
                        recipes={server?.recipes ?? []}
                      />
                    </Suspense>
                    {fieldState.error && <Typography variant="caption" color="error">{fieldState.error.message}</Typography>}
                  </Stack>
                )}
              />
            </Stack>
          </Grid>
        </Grid>
      </Box>

      <LeaveEditorDialog dirtyRef={dirtyRef} sessionKey={sessionKey} onSave={async () => (await save('manual')) !== null} />
      <ConfirmDialog
        open={confirmDelete}
        title="Видалити пост?"
        text={`«${server?.title}» зникне з блогу разом із коментарями.`}
        confirmLabel="Видалити"
        onConfirm={() => void remove()}
        onClose={() => setConfirmDelete(false)}
      />
    </>
  )
}
