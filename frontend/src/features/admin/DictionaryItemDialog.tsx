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
import { adminApi } from '../../api/admin'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { AdminDictionaryItemDto, AdminDictionaryType, UnitGroup } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { UNIT_GROUPS } from './adminLabels'
import { useDictionaryChanged } from './useDictionaryChanged'

interface DictionaryItemDialogProps {
  type: AdminDictionaryType
  /** null — новий запис */
  item: AdminDictionaryItemDto | null
  onClose: () => void
}

type Field = 'name' | 'sortOrder' | 'abbreviation' | 'factorToBase'

/** «12,5» → 12.5; порожнє чи не число → null */
const parseNumber = (text: string) => {
  const value = Number(text.trim().replace(',', '.'))
  return text.trim() === '' || Number.isNaN(value) ? null : value
}

export function DictionaryItemDialog({ type, item, onClose }: DictionaryItemDialogProps) {
  const notify = useNotify()
  const onChanged = useDictionaryChanged()
  const isUnits = type === 'units'
  /** Група й множник вжитої одиниці закриті: інакше змінилися б кількості в рецептах */
  const conversionLocked = (item?.usageCount ?? 0) > 0

  const [name, setName] = useState(item?.name ?? '')
  const [sortOrder, setSortOrder] = useState(item ? String(item.sortOrder) : '')
  const [abbreviation, setAbbreviation] = useState(item?.abbreviation ?? '')
  const [group, setGroup] = useState<UnitGroup>(item?.group ?? 'Mass')
  const [factor, setFactor] = useState(item?.factorToBase ? String(item.factorToBase).replace('.', ',') : '')
  const [errors, setErrors] = useState<Partial<Record<Field, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const base = UNIT_GROUPS[group].base

  const field = (key: Field, value: string, set: (value: string) => void) => ({
    value,
    onChange: (e: { target: { value: string } }) => {
      set(e.target.value)
      setErrors({ ...errors, [key]: undefined })
      setFormError(null)
    },
    error: Boolean(errors[key]),
    helperText: errors[key],
  })

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const order = parseNumber(sortOrder)
    const factorToBase = base ? parseNumber(factor) : 1
    const found: Partial<Record<Field, string>> = {}
    if (!name.trim()) found.name = 'Вкажіть назву.'
    if (sortOrder.trim() && (order === null || !Number.isInteger(order) || order < 0)) found.sortOrder = 'Ціле число від 0.'
    if (isUnits && !abbreviation.trim()) found.abbreviation = 'Вкажіть скорочення.'
    if (isUnits && !(factorToBase && factorToBase > 0)) found.factorToBase = 'Число, більше за нуль.'
    if (Object.keys(found).length > 0) return setErrors(found)

    setBusy(true)
    setFormError(null)
    try {
      await adminApi.saveItem(type, item?.id ?? null, {
        name: name.trim(),
        sortOrder: order,
        abbreviation: isUnits ? abbreviation.trim() : null,
        group: isUnits ? group : null,
        factorToBase: isUnits ? factorToBase : null,
      })
      notify(item ? 'Зміни збережено.' : 'Запис додано.', { severity: 'success' })
      onChanged()
      onClose()
    } catch (e) {
      const server = Object.fromEntries(Object.entries(getProblem(e)?.errors ?? {}).map(([key, messages]) => [key.replace(/^item\./, ''), messages[0]]))
      setErrors(server)
      if (Object.keys(server).length === 0) setFormError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} noValidate sx={{ display: 'contents' }}>
        <DialogTitle>{item ? 'Редагувати запис' : 'Новий запис'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <TextField label="Назва" required autoFocus {...field('name', name, setName)} slotProps={{ htmlInput: { maxLength: 100 } }} />
            {isUnits && (
              <>
                <TextField label="Скорочення" required {...field('abbreviation', abbreviation, setAbbreviation)} slotProps={{ htmlInput: { maxLength: 20 } }} />
                <TextField
                  select
                  label="Група"
                  value={group}
                  disabled={conversionLocked}
                  onChange={(e) => setGroup(e.target.value as UnitGroup)}
                  helperText={conversionLocked ? 'Одиницю вже вжито, тому група й множник закриті.' : undefined}
                >
                  {(Object.keys(UNIT_GROUPS) as UnitGroup[]).map((value) => (
                    <MenuItem key={value} value={value}>
                      {UNIT_GROUPS[value].label}
                    </MenuItem>
                  ))}
                </TextField>
                {base && (
                  <TextField label={`Скільки «${base}» в одній одиниці`} required disabled={conversionLocked} {...field('factorToBase', factor, setFactor)} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
                )}
              </>
            )}
            <TextField
              label="Порядок у списку"
              {...field('sortOrder', sortOrder, setSortOrder)}
              helperText={errors.sortOrder ?? (item ? 'Менше число — вище в списку.' : 'Порожньо — у кінець списку.')}
              slotProps={{ htmlInput: { inputMode: 'numeric' } }}
            />
            {formError && <Alert severity="error">{formError}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={busy}>
            Скасувати
          </Button>
          <Button type="submit" variant="contained" disabled={busy}>
            Зберегти
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
