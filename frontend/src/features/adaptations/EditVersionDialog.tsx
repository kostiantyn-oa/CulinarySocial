import { useState, type FormEvent } from 'react'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { adaptationsApi } from '../../api/adaptations'
import { getErrorMessage } from '../../api/problem'
import type { AdaptationDetailDto } from '../../api/types'
import { VersionFields } from './VersionFields'
import { savedInputs } from './versionDraft'
import { validateVersion, type VersionFieldValues } from './versionValidation'

interface EditVersionDialogProps {
  version: AdaptationDetailDto
  onClose: () => void
  onSaved: (version: AdaptationDetailDto) => void
}

/** Назва, порції, нотатки й прибирання замін. Нову заміну додає помічник на сторінці оригіналу. */
export function EditVersionDialog({ version, onClose, onSaved }: EditVersionDialogProps) {
  const [fields, setFields] = useState<VersionFieldValues>({
    title: version.title,
    servings: String(version.servings),
    notes: version.notes ?? '',
  })
  const [removed, setRemoved] = useState<Set<string>>(new Set())
  const [showErrors, setShowErrors] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const errors = validateVersion(fields)

  const originalNames = new Map(version.groups.flatMap((g) => g.ingredients).map((i) => [i.id, i.original?.name]))
  const rows = version.replacements.filter((r) => r.recipeIngredientId !== null && !removed.has(r.recipeIngredientId))

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (Object.keys(errors).length > 0) {
      setShowErrors(true)
      return
    }
    setSaving(true)
    setError(null)
    try {
      onSaved(
        await adaptationsApi.update(version.id, {
          title: fields.title.trim(),
          servings: Number(fields.servings),
          notes: fields.notes.trim() || null,
          replacements: savedInputs(version).filter((r) => !removed.has(r.recipeIngredientId)),
        }),
      )
    } catch (e) {
      setError(getErrorMessage(e))
      setSaving(false)
    }
  }

  return (
    <Dialog open onClose={saving ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(e) => void submit(e)} sx={{ display: 'contents' }}>
        <DialogTitle>Редагувати версію</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <VersionFields values={fields} onChange={setFields} errors={showErrors ? errors : {}} />
            {rows.length > 0 && (
              <Box>
                <Typography variant="body2" color="textSecondary">
                  Заміни
                </Typography>
                {rows.map((r) => (
                  <Stack key={r.recipeIngredientId} direction="row" spacing={1} sx={{ alignItems: 'center', borderBottom: 1, borderColor: 'divider', py: 0.5 }}>
                    <Typography variant="body2" sx={{ flexGrow: 1 }}>
                      {originalNames.get(r.recipeIngredientId!) ? `${originalNames.get(r.recipeIngredientId!)} → ` : ''}
                      {r.name}
                    </Typography>
                    <IconButton size="small" aria-label={`Прибрати заміну: ${r.name}`} onClick={() => setRemoved((s) => new Set(s).add(r.recipeIngredientId!))}>
                      <DeleteOutlined fontSize="small" />
                    </IconButton>
                  </Stack>
                ))}
              </Box>
            )}
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={saving}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={saving}>
            Зберегти
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
