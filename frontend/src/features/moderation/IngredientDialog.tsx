import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { IngredientInput } from '../../api/types'
import { IngredientFields } from './IngredientFields'
import { ingredientErrors } from './ingredientErrors'

interface IngredientDialogProps {
  title: string
  submitLabel: string
  initial: IngredientInput
  onSubmit: (value: IngredientInput) => Promise<void>
  onClose: () => void
}

/** Картка інгредієнта: схвалення пропозиції модератором і правка довідника адміністратором. */
export function IngredientDialog({ title, submitLabel, initial, onSubmit, onClose }: IngredientDialogProps) {
  const [value, setValue] = useState(initial)
  const [errors, setErrors] = useState<Partial<Record<keyof IngredientInput, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!value.name.trim()) return setErrors({ name: 'Вкажіть назву.' })
    if (!value.categoryId) return setErrors({ categoryId: 'Оберіть категорію.' })
    setBusy(true)
    setFormError(null)
    try {
      await onSubmit(value)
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
        <DialogTitle>{title}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <IngredientFields
              value={value}
              errors={errors}
              onChange={(next) => {
                setValue(next)
                setErrors({})
                setFormError(null)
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
            {submitLabel}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
