import { useMemo, useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogContentText from '@mui/material/DialogContentText'
import DialogTitle from '@mui/material/DialogTitle'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { FormProvider, useForm } from 'react-hook-form'
import { Link as RouterLink, useBlocker, useLocation, useNavigate, useParams } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { recipesApi } from '../api/recipes'
import type { RecipeEditorDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useNotify } from '../components/notify/useNotify'
import { BasicInfoSection } from '../features/recipes/editor/BasicInfoSection'
import { EditorSidebar } from '../features/recipes/editor/EditorSidebar'
import { GallerySection } from '../features/recipes/editor/GallerySection'
import { emptyRecipe, fromDto, type RecipeFormValues, type ServerIds } from '../features/recipes/editor/formModel'
import { IngredientsSection } from '../features/recipes/editor/IngredientsSection'
import { StepsSection } from '../features/recipes/editor/StepsSection'
import { TextsSection } from '../features/recipes/editor/TextsSection'
import { editorQueryKey, useRecipeSaver } from '../features/recipes/editor/useRecipeSaver'

/**
 * /recipes/new і /recipes/:id/edit. Після першого збереження адреса змінюється на …/edit,
 * але редактор не перемонтовується: ключ сесії передається в state навігації.
 */
export default function RecipeEditorPage() {
  const { id } = useParams()
  const location = useLocation()
  const sessionKey = (location.state as { editorSession?: string } | null)?.editorSession ?? location.key

  const query = useQuery({
    queryKey: editorQueryKey(id ?? 'new'),
    queryFn: () => recipesApi.getForEdit(id!),
    enabled: Boolean(id),
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    retry: false,
  })

  if (id && query.isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження рецепта" />
      </Box>
    )
  }

  if (id && query.isError) {
    const status = getProblem(query.error)?.status
    return (
      <Alert severity="error" action={<Button component={RouterLink} to="/studio">До студії</Button>}>
        {status === 404 ? 'Рецепт не знайдено.' : status === 403 ? 'Редагувати рецепт може лише його автор.' : getErrorMessage(query.error)}
      </Alert>
    )
  }

  return <RecipeEditor key={sessionKey} initial={query.data ?? null} sessionKey={sessionKey} />
}

function RecipeEditor({ initial, sessionKey }: { initial: RecipeEditorDto | null; sessionKey: string }) {
  const navigate = useNavigate()
  const notify = useNotify()

  // id рядків із сервера; заповнюється при завантаженні й після кожного збереження
  const ids = useMemo<ServerIds>(() => new Map(), [])
  const defaultValues = useMemo(() => (initial ? fromDto(initial, ids) : emptyRecipe()), [initial, ids])
  const form = useForm<RecipeFormValues>({ defaultValues })

  const { server, setServer, state, dirty, dirtyRef, save, markClean } = useRecipeSaver(form, initial, ids, sessionKey)
  const [publishing, setPublishing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)

  useDocumentTitle(server ? `Редагування: ${server.title}` : 'Новий рецепт')

  // Перехід на іншу сторінку з незбереженими змінами
  const blocker = useBlocker(({ currentLocation, nextLocation }) => {
    // заміна /recipes/new → /recipes/{id}/edit після першого збереження — це той самий редактор
    const sameEditor = (nextLocation.state as { editorSession?: string } | null)?.editorSession === sessionKey
    return dirtyRef.current && !sameEditor && currentLocation.pathname !== nextLocation.pathname
  })

  const saveManually = async () => {
    const dto = await save('manual')
    if (dto) notify('Збережено.', { severity: 'success' })
  }

  const publish = async () => {
    const dto = dirtyRef.current || !server ? await save('manual') : server
    if (!dto) return
    setPublishing(true)
    try {
      const published = await recipesApi.publish(dto.id)
      setServer(published)
      notify('Рецепт опубліковано!', {
        severity: 'success',
        action: { label: 'Відкрити', onClick: () => navigate(`/recipes/${published.slug}`) },
      })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error', autoHideDuration: null })
    } finally {
      setPublishing(false)
    }
  }

  const remove = async () => {
    if (!server) return
    try {
      await recipesApi.remove(server.id)
      markClean() // щоб не спрацювало попередження про незбережені зміни
      notify('Рецепт видалено.', { severity: 'success' })
      navigate('/studio', { replace: true })
    } catch (error) {
      notify(getErrorMessage(error), { severity: 'error' })
    } finally {
      setConfirmDelete(false)
    }
  }

  return (
    <FormProvider {...form}>
      <Box
        component="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          void saveManually()
        }}
        onKeyDown={(e) => {
          // Ctrl+S / ⌘S — зберегти
          if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
            e.preventDefault()
            void saveManually()
          }
        }}
      >
        <Typography variant="h4" component="h1" gutterBottom>
          {server ? 'Редагування рецепта' : 'Новий рецепт'}
        </Typography>

        <Grid container spacing={3}>
          <Grid size={{ xs: 12, md: 4, lg: 3 }} sx={{ order: { md: 2 } }}>
            <EditorSidebar
              server={server}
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
              <BasicInfoSection />
              <GallerySection />
              <IngredientsSection />
              <StepsSection />
              <TextsSection />
            </Stack>
          </Grid>
        </Grid>
      </Box>

      <Dialog open={blocker.state === 'blocked'} onClose={() => blocker.reset?.()}>
        <DialogTitle>Незбережені зміни</DialogTitle>
        <DialogContent>
          <DialogContentText>Якщо вийти зараз, останні зміни буде втрачено.</DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => blocker.reset?.()}>Залишитися</Button>
          <Button color="error" onClick={() => blocker.proceed?.()}>
            Вийти без збереження
          </Button>
          <Button
            variant="contained"
            onClick={async () => {
              const dto = await save('manual')
              if (dto) blocker.proceed?.()
              else blocker.reset?.()
            }}
          >
            Зберегти й вийти
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={confirmDelete} onClose={() => setConfirmDelete(false)}>
        <DialogTitle>Видалити рецепт?</DialogTitle>
        <DialogContent>
          <DialogContentText>
            «{server?.title}» зникне з сайту, зі стрічки й з колекцій інших користувачів.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConfirmDelete(false)}>Скасувати</Button>
          <Button color="error" variant="contained" onClick={() => void remove()}>
            Видалити
          </Button>
        </DialogActions>
      </Dialog>
    </FormProvider>
  )
}
