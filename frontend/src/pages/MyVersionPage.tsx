import { useState } from 'react'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import PrintOutlined from '@mui/icons-material/PrintOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useNavigate, useParams } from 'react-router-dom'
import { adaptationsApi } from '../api/adaptations'
import { getErrorMessage, getProblem } from '../api/problem'
import type { AdaptationDetailDto } from '../api/types'
import { LoadError } from '../components/LoadError'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { useNotify } from '../components/notify/useNotify'
import { EditVersionDialog } from '../features/adaptations/EditVersionDialog'
import { VersionIngredients } from '../features/adaptations/VersionIngredients'
import { adaptationKeys } from '../features/adaptations/adaptationKeys'
import { savedInputs } from '../features/adaptations/versionDraft'
import { useAllergenNames } from '../features/dictionaries/useDictionaries'
import { dietLabels } from '../features/recipes/labels'
import { StepsList } from '../features/recipes/page/StepsList'

/** /my-versions/:id — рецепт автора з накладеними змінами, нотатки й посилання на оригінал. */
export default function MyVersionPage() {
  const { id = '' } = useParams()
  return <VersionView key={id} id={id} />
}

function VersionView({ id }: { id: string }) {
  const navigate = useNavigate()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const allergenName = useAllergenNames()
  const [editing, setEditing] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [busy, setBusy] = useState(false)

  const { data: version, isPending, isError, error, refetch } = useQuery({
    queryKey: adaptationKeys.detail(id),
    queryFn: () => adaptationsApi.get(id),
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })
  useDocumentTitle(version ? `${version.recipe?.title ?? 'Моя версія'}: ${version.title}` : isError ? 'Версію не знайдено' : undefined)

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження версії" />
      </Box>
    )
  }
  if (isError) {
    return (
      <LoadError
        error={error}
        notFoundTitle="Версію не знайдено"
        notFoundText="Можливо, ви її видалили."
        back={{ to: '/my-versions', label: 'Мої версії' }}
        onRetry={() => void refetch()}
      />
    )
  }

  const applySaved = (saved: AdaptationDetailDto) => {
    queryClient.setQueryData(adaptationKeys.detail(id), saved)
    void queryClient.invalidateQueries({ queryKey: ['adaptations', 'mine'] })
    void queryClient.invalidateQueries({ queryKey: ['reviews'] }) // назва версії є на відгуку
  }

  const acceptOriginal = async () => {
    setBusy(true)
    try {
      applySaved(
        await adaptationsApi.update(id, {
          title: version.title,
          servings: version.servings,
          notes: version.notes,
          replacements: savedInputs(version),
          acceptOriginal: true,
        }),
      )
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  const remove = async () => {
    setBusy(true)
    try {
      await adaptationsApi.remove(id)
      void queryClient.invalidateQueries({ queryKey: ['adaptations', 'mine'] })
      void queryClient.invalidateQueries({ queryKey: ['reviews'] })
      notify('Версію видалено.', { severity: 'success' })
      navigate('/my-versions', { replace: true })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
      setBusy(false)
    }
  }

  const { recipe, labels } = version
  const orphans = version.replacements.filter((r) => r.recipeIngredientId === null)

  return (
    <Stack spacing={4} component="article">
      <Stack spacing={1.5}>
        <Link component={RouterLink} to="/my-versions" underline="hover" sx={{ alignSelf: 'flex-start', displayPrint: 'none' }}>
          ← Мої версії
        </Link>
        <Typography variant="h3" component="h1" sx={{ fontSize: { xs: '2rem', md: '2.6rem' }, fontWeight: 700, overflowWrap: 'anywhere' }}>
          {recipe ? recipe.title : 'Рецепт недоступний'}
        </Typography>
        <Typography variant="h6" component="p" sx={{ fontWeight: 400, overflowWrap: 'anywhere' }}>
          Моя версія: {version.title}
        </Typography>
        {recipe && (
          <Typography color="textSecondary">
            Оригінал:{' '}
            <Link component={RouterLink} to={`/recipes/${recipe.slug}`}>
              {recipe.title}
            </Link>
            , автор{' '}
            <Link component={RouterLink} to={`/u/${recipe.author.userName}`}>
              {recipe.author.displayName}
            </Link>
          </Typography>
        )}
        {labels && (
          <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {dietLabels(labels).map((d) => (
              <Chip key={d} size="small" color="success" variant="outlined" label={d} />
            ))}
            {labels.allergenSlugs.map((a) => (
              <Chip key={a} size="small" color="warning" variant="outlined" label={`Містить: ${allergenName(a).toLowerCase()}`} />
            ))}
          </Stack>
        )}
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', displayPrint: 'none' }}>
          <Button variant="outlined" startIcon={<EditOutlined />} onClick={() => setEditing(true)}>
            Редагувати
          </Button>
          <Button variant="outlined" startIcon={<PrintOutlined />} onClick={() => window.print()}>
            Друк
          </Button>
          <Button variant="outlined" color="error" startIcon={<DeleteOutlined />} onClick={() => setConfirmDelete(true)}>
            Видалити
          </Button>
        </Stack>
      </Stack>

      {version.isOutdated && recipe && (
        <Alert
          severity="warning"
          sx={{ displayPrint: 'none', flexWrap: { xs: 'wrap', sm: 'nowrap' } }}
          action={
            <Button color="inherit" size="small" onClick={() => void acceptOriginal()} disabled={busy}>
              Зрозуміло
            </Button>
          }
        >
          <strong>Оригінальний рецепт змінено.</strong> Нижче — нова редакція автора з вашими змінами: перевірте, чи вони ще підходять.
          {orphans.length > 0 && <> Автор прибрав інгредієнти, для яких ви мали заміни: {orphans.map((o) => o.name.toLowerCase()).join(', ')}.</>}
        </Alert>
      )}
      {!recipe && (
        <Alert severity="info">
          Автор видалив або приховав оригінальний рецепт. Ваші зміни збережено; якщо рецепт повернеться, версія знову відкриється повністю.
        </Alert>
      )}

      {version.notes && (
        <Box component="section">
          <Typography variant="h5" component="h2" gutterBottom>
            Мої нотатки
          </Typography>
          <Typography sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{version.notes}</Typography>
        </Box>
      )}

      {recipe ? (
        <Grid container spacing={4}>
          <Grid size={{ xs: 12, md: 5 }}>
            <VersionIngredients version={version} />
          </Grid>
          <Grid size={{ xs: 12, md: 7 }}>
            <StepsList title={recipe.title} steps={version.steps} ingredients={{ servings: version.servings, groups: version.groups }} />
          </Grid>
        </Grid>
      ) : (
        version.replacements.length > 0 && (
          <Box component="section">
            <Typography variant="h5" component="h2" gutterBottom>
              Мої заміни
            </Typography>
            <Stack component="ul" spacing={0.5} sx={{ m: 0, pl: 2.5 }}>
              {version.replacements.map((r) => (
                <Typography component="li" key={r.recipeIngredientId ?? r.ingredientId}>
                  {r.name}
                </Typography>
              ))}
            </Stack>
          </Box>
        )
      )}

      <Typography variant="caption" color="textSecondary">
        Перевіряйте склад продуктів. Помічник не замінює консультацію лікаря.
      </Typography>

      {editing && (
        <EditVersionDialog
          version={version}
          onClose={() => setEditing(false)}
          onSaved={(saved) => {
            applySaved(saved)
            setEditing(false)
            notify('Версію оновлено.', { severity: 'success' })
          }}
        />
      )}
      <ConfirmDialog
        open={confirmDelete}
        title="Видалити версію?"
        text="Ваші заміни й нотатки зникнуть. Оригінальний рецепт і ваш відгук залишаться."
        confirmLabel="Видалити"
        busy={busy}
        onClose={() => setConfirmDelete(false)}
        onConfirm={() => void remove()}
      />
    </Stack>
  )
}
