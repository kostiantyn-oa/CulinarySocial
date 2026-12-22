import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { adaptationsApi } from '../../api/adaptations'
import { getErrorMessage } from '../../api/problem'
import type { AdaptationSummaryDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { adaptationKeys } from './adaptationKeys'
import { VersionFields } from './VersionFields'
import { VERSION_TITLE_MAX, mergeIntoVersion, newVersionRequest, type VersionDraft } from './versionDraft'
import { validateVersion, type VersionFieldValues } from './versionValidation'

const NEW = 'new'

interface SaveVersionDialogProps {
  recipeId: string
  draft: VersionDraft
  /** Мої версії цього рецепта: заміну можна додати до наявної */
  versions: AdaptationSummaryDto[]
  onClose: () => void
}

/** Зберегти результат помічника: нова версія або доповнення наявної. */
export function SaveVersionDialog({ recipeId, draft, versions, onClose }: SaveVersionDialogProps) {
  const navigate = useNavigate()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [target, setTarget] = useState(NEW)
  const [fields, setFields] = useState<VersionFieldValues>({
    title: draft.title.slice(0, VERSION_TITLE_MAX),
    servings: String(draft.servings ?? draft.baseServings),
    notes: draft.notes ?? '',
  })
  const [showErrors, setShowErrors] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const errors = validateVersion(fields)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    event.stopPropagation()
    if (target === NEW && Object.keys(errors).length > 0) {
      setShowErrors(true)
      return
    }
    setSaving(true)
    setError(null)
    try {
      const saved =
        target === NEW
          ? await adaptationsApi.create(recipeId, newVersionRequest(draft, { ...fields, servings: Number(fields.servings) }))
          : await adaptationsApi.update(target, mergeIntoVersion(await adaptationsApi.get(target), draft))
      void queryClient.invalidateQueries({ queryKey: adaptationKeys.all })
      notify(`Збережено у версію «${saved.title}».`, {
        severity: 'success',
        action: { label: 'Відкрити', onClick: () => navigate(`/my-versions/${saved.id}`) },
      })
      onClose()
    } catch (e) {
      setError(getErrorMessage(e))
      setSaving(false)
    }
  }

  return (
    <Dialog open onClose={saving ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(e) => void submit(e)} sx={{ display: 'contents' }}>
        <DialogTitle>Моя версія рецепта</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {draft.replacements.length > 0 && (
              <Stack component="ul" spacing={0.5} sx={{ m: 0, pl: 2.5 }}>
                {draft.replacements.map((r) => (
                  <Typography component="li" key={r.recipeIngredientId} variant="body2">
                    {r.from} → {r.to}
                  </Typography>
                ))}
              </Stack>
            )}
            {versions.length > 0 && (
              <TextField select label="Куди зберегти" value={target} onChange={(e) => setTarget(e.target.value)}>
                <MenuItem value={NEW}>Нова версія</MenuItem>
                {versions.map((v) => (
                  <MenuItem key={v.id} value={v.id}>
                    Додати до «{v.title}»
                  </MenuItem>
                ))}
              </TextField>
            )}
            {target === NEW ? (
              <VersionFields values={fields} onChange={setFields} errors={showErrors ? errors : {}} />
            ) : (
              <Typography variant="body2" color="textSecondary">
                Зміни додадуться до версії. Якщо в ній уже є заміна цього інгредієнта, нова її витіснить.
              </Typography>
            )}
            <Typography variant="caption" color="textSecondary">
              Версію бачите лише ви. Автор і посилання на оригінал зберігаються.
            </Typography>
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
