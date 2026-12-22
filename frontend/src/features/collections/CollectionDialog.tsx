import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import FormControlLabel from '@mui/material/FormControlLabel'
import FormHelperText from '@mui/material/FormHelperText'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import { collectionsApi } from '../../api/collections'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { CollectionDetailDto, CollectionSummaryDto, MediaRef } from '../../api/types'
import { ImageUpload } from '../media/ImageUpload'

const NAME_MAX = 80
const DESCRIPTION_MAX = 500

interface CollectionDialogProps {
  /** Є — редагування, немає — нова колекція */
  collection?: CollectionDetailDto
  onClose: () => void
  onSaved: (collection: CollectionSummaryDto) => void | Promise<void>
}

/** Створення й редагування колекції. Монтується лише відкритою — тож стан форми завжди свіжий. */
export function CollectionDialog({ collection, onClose, onSaved }: CollectionDialogProps) {
  const [name, setName] = useState(collection?.name ?? '')
  const [description, setDescription] = useState(collection?.description ?? '')
  const [isPublic, setIsPublic] = useState(collection?.isPublic ?? false)
  const [cover, setCover] = useState<MediaRef | null>(collection?.customCover ?? null)
  const [errors, setErrors] = useState<Record<string, string | undefined>>({})
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    // діалог відкривають і всередині сторінок з іншими формами
    event.stopPropagation()
    if (!name.trim()) {
      setErrors({ name: 'Вкажіть назву колекції.' })
      return
    }
    setBusy(true)
    setErrors({})
    try {
      const body = { name: name.trim(), description: description.trim() || null, coverId: cover?.id ?? null, isPublic }
      const saved = collection ? await collectionsApi.update(collection.id, body) : await collectionsApi.create(body)
      await onSaved(saved)
      onClose()
    } catch (e) {
      const fields = getProblem(e)?.errors
      setErrors(
        fields
          ? { name: fields.name?.[0], description: fields.description?.[0], cover: fields.coverId?.[0] }
          : { form: getErrorMessage(e) },
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} fullWidth maxWidth="sm">
      <form onSubmit={(e) => void submit(e)} noValidate>
        <DialogTitle>{collection ? 'Редагування колекції' : 'Нова колекція'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <TextField
              label="Назва"
              required
              autoFocus={!collection}
              value={name}
              onChange={(e) => {
                setName(e.target.value)
                setErrors((current) => ({ ...current, name: undefined }))
              }}
              disabled={collection?.isDefault}
              error={Boolean(errors.name)}
              helperText={errors.name ?? (collection?.isDefault ? 'Цю колекцію не можна перейменувати.' : undefined)}
              slotProps={{ htmlInput: { maxLength: NAME_MAX } }}
            />
            <TextField
              label="Опис"
              multiline
              minRows={2}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              error={Boolean(errors.description)}
              helperText={errors.description ?? `${description.length} / ${DESCRIPTION_MAX}`}
              slotProps={{ htmlInput: { maxLength: DESCRIPTION_MAX } }}
            />
            <div>
              <ImageUpload value={cover} onChange={setCover} label="Обкладинка" deleteOnRemove={false} />
              {errors.cover ? (
                <FormHelperText error>{errors.cover}</FormHelperText>
              ) : (
                <FormHelperText>Без власної обкладинки покажемо фото першого рецепта.</FormHelperText>
              )}
            </div>
            <div>
              <FormControlLabel control={<Switch checked={isPublic} onChange={(e) => setIsPublic(e.target.checked)} />} label="Публічна колекція" />
              <FormHelperText sx={{ mt: 0 }}>
                {isPublic ? 'Її видно всім у вашому профілі.' : 'Її бачите лише ви.'}
              </FormHelperText>
            </div>
            {errors.form && <Alert severity="error">{errors.form}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            {collection ? 'Зберегти' : 'Створити'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}
