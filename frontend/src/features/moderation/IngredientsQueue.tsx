import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { moderationApi } from '../../api/moderation'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { IngredientDto, IngredientInput, PendingIngredientDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { formatDate } from '../../lib/date'
import { plural } from '../../lib/plural'
import { IngredientAutocomplete } from '../dictionaries/IngredientAutocomplete'
import { UserName } from '../users/UserLabel'
import { IngredientFields } from './IngredientFields'
import { ingredientErrors } from './ingredientErrors'
import { QueueList } from './QueueList'
import { ReasonDialog } from './ReasonDialog'
import { useModerated } from './useModerated'

/** Пропозиції нових інгредієнтів: схвалити, об'єднати з наявним або відхилити. */
export function IngredientsQueue() {
  return (
    <QueueList
      queryKey={['ingredients']}
      fetchPage={moderationApi.ingredients}
      empty="Нових пропозицій немає."
      itemKey={(item) => item.id}
      renderItem={(item) => <PendingIngredient item={item} />}
    />
  )
}

function PendingIngredient({ item }: { item: PendingIngredientDto }) {
  const notify = useNotify()
  const onDone = useModerated()
  const [dialog, setDialog] = useState<'approve' | 'merge' | 'reject' | null>(null)
  const close = () => setDialog(null)

  return (
    <Card>
      <CardContent>
        <Stack spacing={1.5}>
          <Typography variant="h6" component="h3" sx={{ overflowWrap: 'anywhere' }}>
            {item.name}
          </Typography>
          <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <UserName user={item.suggestedBy} />
            <Typography variant="body2" color="textSecondary">
              {formatDate(item.createdAt)} ·{' '}
              {item.recipesCount > 0 ? `уже в ${item.recipesCount} ${plural(item.recipesCount, ['рецепті', 'рецептах', 'рецептах'])}` : 'у рецептах ще не використано'}
            </Typography>
          </Stack>
          <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
            <Button variant="contained" onClick={() => setDialog('approve')}>
              Схвалити
            </Button>
            <Button variant="outlined" onClick={() => setDialog('merge')}>
              Об'єднати з наявним
            </Button>
            <Button color="error" onClick={() => setDialog('reject')}>
              Відхилити
            </Button>
          </Stack>
        </Stack>
      </CardContent>
      {dialog === 'approve' && <ApproveDialog item={item} onClose={close} onDone={onDone} />}
      {dialog === 'merge' && <MergeDialog item={item} onClose={close} onDone={onDone} />}
      {dialog === 'reject' && (
        <ReasonDialog
          title={`Відхилити «${item.name}»?`}
          text="Автор побачить причину й замінить інгредієнт у своїх рецептах. Якщо такий продукт уже є під іншою назвою, краще об'єднайте."
          confirmLabel="Відхилити"
          color="error"
          required
          onClose={close}
          onConfirm={async (reason) => {
            await moderationApi.rejectIngredient(item.id, reason)
            notify('Пропозицію відхилено.', { severity: 'success' })
            onDone()
          }}
        />
      )}
    </Card>
  )
}

interface IngredientDialogProps {
  item: PendingIngredientDto
  onClose: () => void
  onDone: () => void
}

function ApproveDialog({ item, onClose, onDone }: IngredientDialogProps) {
  const notify = useNotify()
  const [value, setValue] = useState<IngredientInput>({ name: item.name, categoryId: '', isVegan: false, isVegetarian: false, isBasic: false, allergenIds: [], synonyms: [] })
  const [errors, setErrors] = useState<Partial<Record<keyof IngredientInput, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!value.categoryId) return setErrors({ categoryId: 'Оберіть категорію.' })
    setBusy(true)
    setFormError(null)
    try {
      await moderationApi.approveIngredient(item.id, value)
      notify('Інгредієнт додано до довідника.', { severity: 'success' })
      onDone()
      onClose()
    } catch (e) {
      const fields = ingredientErrors(getProblem(e)?.errors)
      setErrors(fields)
      if (Object.keys(fields).length === 0) setFormError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="sm" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>Схвалити інгредієнт</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <IngredientFields
              value={value}
              errors={errors}
              onChange={(next) => {
                setValue(next)
                setErrors({})
              }}
            />
            <Typography variant="body2" color="textSecondary">
              Мітки дієт і алергени рецептів із цим інгредієнтом перерахуються автоматично.
            </Typography>
            {formError && <Alert severity="error">{formError}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Схвалити
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}

function MergeDialog({ item, onClose, onDone }: IngredientDialogProps) {
  const notify = useNotify()
  const [target, setTarget] = useState<IngredientDto | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!target) return setError('Оберіть наявний інгредієнт.')
    setBusy(true)
    try {
      await moderationApi.mergeIngredient(item.id, target.id)
      notify(`Об'єднано з «${target.name}».`, { severity: 'success' })
      onDone()
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>Об'єднати «{item.name}»</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <IngredientAutocomplete
              label="Наявний інгредієнт"
              value={target}
              allowSuggest={false}
              onChange={(value) => {
                setTarget(value)
                setError(null)
              }}
              error={Boolean(error)}
              helperText={error ?? undefined}
            />
            <Typography variant="body2" color="textSecondary">
              Рецепти, списки покупок і збережені версії перейдуть на нього, а «{item.name}» стане його синонімом.
            </Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Об'єднати
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
