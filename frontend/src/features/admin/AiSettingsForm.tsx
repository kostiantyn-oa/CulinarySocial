import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import FormControlLabel from '@mui/material/FormControlLabel'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage, getProblem } from '../../api/problem'
import type { AiSettingsDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'

type Field = 'model' | 'userDailyLimit' | 'globalDailyLimit'

/** Скільки безкоштовних запитів на добу дає OpenRouter (специфікація) */
const FREE_QUOTA = 50

/** Налаштування помічника. Початкові значення беруться один раз: фонове оновлення не зітре введене. */
export function AiSettingsForm({ initial }: { initial: AiSettingsDto }) {
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [saved, setSaved] = useState(initial)
  const [enabled, setEnabled] = useState(initial.enabled)
  const [useMock, setUseMock] = useState(initial.useMock)
  const [model, setModel] = useState(initial.model)
  const [userLimit, setUserLimit] = useState(String(initial.userDailyLimit))
  const [globalLimit, setGlobalLimit] = useState(String(initial.globalDailyLimit))
  const [errors, setErrors] = useState<Partial<Record<Field, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const isDirty =
    enabled !== saved.enabled || useMock !== saved.useMock || model !== saved.model || userLimit !== String(saved.userDailyLimit) || globalLimit !== String(saved.globalDailyLimit)
  const edit = (key: Field, set: (value: string) => void) => (e: { target: { value: string } }) => {
    set(e.target.value)
    setErrors({ ...errors, [key]: undefined })
    setFormError(null)
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const limits = { userDailyLimit: Number(userLimit), globalDailyLimit: Number(globalLimit) }
    const found: Partial<Record<Field, string>> = {}
    for (const key of ['userDailyLimit', 'globalDailyLimit'] as const) {
      if (!Number.isInteger(limits[key]) || limits[key] < 1) found[key] = 'Ціле число від 1.'
    }
    if (Object.keys(found).length > 0) return setErrors(found)

    setBusy(true)
    setFormError(null)
    try {
      const next = await adminApi.saveAiSettings({ enabled, useMock, model: model.trim(), ...limits })
      setSaved(next)
      setModel(next.model)
      queryClient.setQueryData(['admin', 'ai-settings'], next)
      void queryClient.invalidateQueries({ queryKey: ['admin', 'ai-stats'] })
      void queryClient.invalidateQueries({ queryKey: ['assistant'] })
      notify('Налаштування збережено й уже діють.', { severity: 'success' })
    } catch (e) {
      const server = Object.fromEntries(Object.entries(getProblem(e)?.errors ?? {}).map(([key, messages]) => [key, messages[0]]))
      setErrors(server)
      if (Object.keys(server).length === 0) setFormError(getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card component="section">
      <CardContent>
        <Stack component="form" spacing={2.5} onSubmit={(e) => void submit(e)} noValidate sx={{ maxWidth: 560 }}>
          <Typography variant="h6" component="h2">
            Налаштування
          </Typography>
          <Box>
            <FormControlLabel control={<Switch checked={enabled} onChange={(e) => setEnabled(e.target.checked)} />} label="Помічник увімкнено" />
            <Typography variant="body2" color="textSecondary">
              Якщо вимкнути, пошук за залишками, порції та список покупок працюватимуть далі: їм ШІ не потрібен.
            </Typography>
          </Box>
          <Box>
            <FormControlLabel
              control={
                <Switch
                  checked={useMock}
                  onChange={(e) => {
                    setUseMock(e.target.checked)
                    setFormError(null)
                  }}
                />
              }
              label="Тестовий режим"
            />
            <Typography variant="body2" color="textSecondary">
              Готові відповіді без мережі: квота OpenRouter не витрачається. {saved.hasApiKey ? 'Ключ OpenRouter задано.' : 'Ключ OpenRouter не задано, тож справжній ШІ недоступний.'}
            </Typography>
          </Box>
          <TextField
            label="ID моделі"
            required
            value={model}
            onChange={edit('model', setModel)}
            error={Boolean(errors.model)}
            helperText={
              errors.model ?? (
                <>
                  Назва з каталогу{' '}
                  <Link href="https://openrouter.ai/models" target="_blank" rel="noopener noreferrer">
                    OpenRouter
                  </Link>
                  . Якщо модель недоступна, відповість резервна: {saved.fallbackModel}.
                </>
              )
            }
          />
          {!useMock && model.trim() !== '' && !model.trim().endsWith(':free') && (
            <Alert severity="warning">У назві немає «:free»: така модель, імовірно, платна, і запити списуватимуть кошти з вашого рахунку OpenRouter.</Alert>
          )}
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              label="Запитів на людину за день"
              value={userLimit}
              onChange={edit('userDailyLimit', setUserLimit)}
              error={Boolean(errors.userDailyLimit)}
              helperText={errors.userDailyLimit}
              slotProps={{ htmlInput: { inputMode: 'numeric' } }}
              sx={{ flex: 1 }}
            />
            <TextField
              label="Звернень на весь сайт за добу"
              value={globalLimit}
              onChange={edit('globalDailyLimit', setGlobalLimit)}
              error={Boolean(errors.globalDailyLimit)}
              helperText={errors.globalDailyLimit ?? (Number(globalLimit) > FREE_QUOTA ? `Безкоштовна квота OpenRouter — ${FREE_QUOTA}.` : undefined)}
              slotProps={{ htmlInput: { inputMode: 'numeric' } }}
              sx={{ flex: 1 }}
            />
          </Stack>
          {formError && <Alert severity="error">{formError}</Alert>}
          <Button type="submit" variant="contained" disabled={busy || !isDirty} sx={{ alignSelf: 'flex-start' }}>
            Зберегти
          </Button>
        </Stack>
      </CardContent>
    </Card>
  )
}
