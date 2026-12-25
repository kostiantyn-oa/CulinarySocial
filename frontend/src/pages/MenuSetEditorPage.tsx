import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { Link as RouterLink, useLocation, useNavigate, useParams } from 'react-router-dom'
import { menusApi } from '../api/menus'
import { getErrorMessage, getProblem } from '../api/problem'
import type { MenuLayout, MenuSetEditorDto } from '../api/types'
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
import { countItems, toFormValues, toRequest, type MenuFormValues } from '../features/menus/editor/menuForm'
import { MenuSectionsEditor } from '../features/menus/editor/MenuSectionsEditor'
import { dishes } from '../features/menus/menuLabels'

const TITLE_MAX = 150
const DESCRIPTION_MAX = 2000
const MAX_TAGS = 5

const editorQueryKey = (id: string) => ['menus', 'edit', id] as const

/** /menus/new і /menus/:id/edit — конструктор сету меню, лише кухарі. */
export default function MenuSetEditorPage() {
  const { id } = useParams()
  const location = useLocation()
  const sessionKey = (location.state as { editorSession?: string } | null)?.editorSession ?? location.key

  const query = useQuery({
    queryKey: editorQueryKey(id ?? 'new'),
    queryFn: () => menusApi.getForEdit(id!),
    enabled: Boolean(id),
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    retry: false,
  })

  if (id && query.isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження сету меню" />
      </Box>
    )
  }
  if (id && query.isError) {
    const status = getProblem(query.error)?.status
    return (
      <Alert severity="error" action={<Button component={RouterLink} to="/studio?section=menus">До студії</Button>}>
        {status === 404 ? 'Сет меню не знайдено.' : status === 403 ? 'Редагувати сет може лише його автор.' : getErrorMessage(query.error)}
      </Alert>
    )
  }
  return <MenuEditor key={sessionKey} initial={query.data ?? null} sessionKey={sessionKey} />
}

function MenuEditor({ initial, sessionKey }: { initial: MenuSetEditorDto | null; sessionKey: string }) {
  const navigate = useNavigate()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [publishing, setPublishing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  const [defaultValues] = useState(() => toFormValues(initial))
  const form = useForm<MenuFormValues>({ defaultValues })
  const {
    register,
    control,
    formState: { errors },
  } = form
  const layout = useWatch({ control, name: 'layout' })
  const sections = useWatch({ control, name: 'sections' })

  const { server, setServer, state, dirty, dirtyRef, save, markClean } = useDraftSaver<MenuFormValues, MenuSetEditorDto>({
    form,
    initial,
    sessionKey,
    editPath: (dto) => `/menus/${dto.id}/edit`,
    canSave: (values, mode) => {
      if (values.title.trim() !== '') return true
      if (mode === 'manual') form.setError('title', { type: 'required', message: 'Вкажіть назву сету.' }, { shouldFocus: true })
      return false
    },
    persist: (values, current) => (current ? menusApi.update(current.id, toRequest(values)) : menusApi.create(toRequest(values))),
    showErrors: (serverErrors) => {
      let general: string | undefined
      const fields: Record<string, 'title' | 'description' | 'cover' | 'tagIds' | 'sections'> = {
        title: 'title',
        description: 'description',
        coverId: 'cover',
        tagIds: 'tagIds',
        sections: 'sections',
      }
      for (const [key, [message]] of Object.entries(serverErrors)) {
        const field = fields[key.replace(/^menu\.?/, '')]
        if (field) form.setError(field, { type: 'server', message })
        else general ??= message
      }
      return general
    },
    onServer: (dto) => {
      queryClient.setQueryData(editorQueryKey(dto.id), dto)
      for (const key of ['detail', 'list', 'tags', 'saved', dto.id]) void queryClient.invalidateQueries({ queryKey: ['menus', key] })
      void queryClient.invalidateQueries({ queryKey: ['studio'] })
    },
  })

  useDocumentTitle(server ? `Редагування: ${server.title}` : 'Новий сет меню')

  const saveManually = async () => {
    if (await save('manual')) notify('Збережено.', { severity: 'success' })
  }

  const publish = async () => {
    const dto = dirtyRef.current || !server ? await save('manual') : server
    if (!dto) return
    setPublishing(true)
    try {
      const published = await menusApi.publish(dto.id)
      setServer(published)
      notify('Сет меню опубліковано!', { severity: 'success', action: { label: 'Відкрити', onClick: () => navigate(`/menus/${published.slug}`) } })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error', autoHideDuration: null })
    } finally {
      setPublishing(false)
    }
  }

  const remove = async () => {
    if (!server) return
    try {
      await menusApi.remove(server.id)
      markClean() // щоб не спрацювало попередження про незбережені зміни
      for (const key of ['menus', 'studio']) void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
      notify('Сет меню видалено.', { severity: 'success' })
      navigate('/studio?section=menus', { replace: true })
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
          {server ? 'Редагування сету меню' : 'Новий сет меню'}
        </Typography>
        {server?.status === 'Hidden' && (
          <Box sx={{ mb: 3 }}>
            <HiddenNotice type="MenuSet" id={server.id} isOwner />
          </Box>
        )}
        <Grid container spacing={3}>
          <Grid size={{ xs: 12, md: 4, lg: 3 }} sx={{ order: { md: 2 } }}>
            <ContentSidebar
              server={server}
              publicPath="/menus"
              publishedName="Опублікований сет"
              deleteLabel="Видалити сет"
              summary={dishes(countItems(sections))}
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
              <TextField
                label="Назва"
                required
                fullWidth
                {...muiField(register('title', { onChange: () => form.clearErrors('title') }), errors.title)}
                slotProps={{ htmlInput: { maxLength: TITLE_MAX } }}
              />
              <TextField label="Опис" fullWidth multiline minRows={3} {...muiField(register('description'), errors.description)} slotProps={{ htmlInput: { maxLength: DESCRIPTION_MAX } }} />
              <Controller
                control={control}
                name="cover"
                render={({ field, fieldState }) => (
                  <Stack spacing={0.5}>
                    <ImageUpload label="Обкладинка" value={field.value} onChange={field.onChange} deleteOnRemove={false} />
                    <Typography variant="caption" color={fieldState.error ? 'error' : 'textSecondary'}>
                      {fieldState.error?.message ?? 'Без обкладинки покажемо фото першої страви'}
                    </Typography>
                  </Stack>
                )}
              />
              <Controller
                control={control}
                name="tagIds"
                render={({ field, fieldState }) => <TagsField value={field.value} onChange={field.onChange} max={MAX_TAGS} error={fieldState.error?.message} />}
              />

              <Stack spacing={2}>
                <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 1 }}>
                  <Typography variant="h5" component="h2">
                    Страви
                  </Typography>
                  <Controller
                    control={control}
                    name="layout"
                    render={({ field }) => (
                      <ToggleButtonGroup
                        exclusive
                        size="small"
                        value={field.value}
                        aria-label="Розкладка сету"
                        onChange={(_, value: MenuLayout | null) => value && field.onChange(value)}
                      >
                        <ToggleButton value="Sections" sx={{ textTransform: 'none', px: 2 }}>
                          За секціями
                        </ToggleButton>
                        <ToggleButton value="Days" sx={{ textTransform: 'none', px: 2 }}>
                          За днями
                        </ToggleButton>
                      </ToggleButtonGroup>
                    )}
                  />
                </Stack>
                {errors.sections?.message && <Alert severity="error">{errors.sections.message}</Alert>}
                <Controller control={control} name="sections" render={({ field }) => <MenuSectionsEditor layout={layout} value={field.value} onChange={field.onChange} />} />
              </Stack>
            </Stack>
          </Grid>
        </Grid>
      </Box>

      <LeaveEditorDialog dirtyRef={dirtyRef} sessionKey={sessionKey} onSave={async () => (await save('manual')) !== null} />
      <ConfirmDialog
        open={confirmDelete}
        title="Видалити сет меню?"
        text={`«${server?.title}» зникне з сайту разом із коментарями. Самі рецепти залишаться.`}
        confirmLabel="Видалити"
        onConfirm={() => void remove()}
        onClose={() => setConfirmDelete(false)}
      />
    </>
  )
}
