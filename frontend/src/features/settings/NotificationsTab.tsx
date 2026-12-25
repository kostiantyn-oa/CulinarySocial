import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import CircularProgress from '@mui/material/CircularProgress'
import FormControlLabel from '@mui/material/FormControlLabel'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import Typography from '@mui/material/Typography'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { notificationsApi } from '../../api/notifications'
import { getErrorMessage } from '../../api/problem'
import type { NotificationSettingsDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'

const OPTIONS: { key: keyof NotificationSettingsDto; label: string; hint: string }[] = [
  { key: 'newContent', label: 'Нове від авторів', hint: 'Рецепти, пости й сети меню тих, на кого ви підписані' },
  { key: 'reviews', label: 'Відгуки', hint: 'Нові відгуки до ваших рецептів' },
  { key: 'comments', label: 'Коментарі', hint: 'Нові коментарі під вашими рецептами, постами й сетами' },
  { key: 'replies', label: 'Відповіді', hint: 'Відповіді на ваші коментарі та відгуки' },
  { key: 'followers', label: 'Підписники', hint: 'Хтось підписується на вас' },
  { key: 'authorsChoice', label: '«Вибір автора»', hint: 'Автор рецепта відзначає ваш відгук' },
]

const QUERY_KEY = ['me', 'notification-settings']

/** Перемикач на кожен вид; зберігається одразу, а при помилці повертається назад. */
export function NotificationsTab() {
  const notify = useNotify()
  const queryClient = useQueryClient()
  const { data, isPending, isError, error } = useQuery({ queryKey: QUERY_KEY, queryFn: () => notificationsApi.settings() })

  const save = useMutation({
    scope: { id: 'notification-settings' }, // швидкі кліки зберігаються по черзі, а не наввипередки
    mutationFn: (next: NotificationSettingsDto) => notificationsApi.updateSettings(next),
    onError: (e) => {
      notify(getErrorMessage(e), { severity: 'error' })
      void queryClient.invalidateQueries({ queryKey: QUERY_KEY })
    },
  })

  if (isPending) return <CircularProgress aria-label="Завантаження налаштувань" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  const toggle = (key: keyof NotificationSettingsDto, value: boolean) => {
    const next = { ...data, [key]: value }
    queryClient.setQueryData(QUERY_KEY, next)
    save.mutate(next)
  }

  return (
    <Stack spacing={2.5} sx={{ maxWidth: 720 }}>
      {OPTIONS.map(({ key, label, hint }) => (
        <FormControlLabel
          key={key}
          control={<Switch checked={data[key]} onChange={(e) => toggle(key, e.target.checked)} />}
          sx={{ alignItems: 'flex-start' }}
          label={
            <Box sx={{ pt: 0.75 }}>
              <Typography>{label}</Typography>
              <Typography variant="body2" color="textSecondary">
                {hint}
              </Typography>
            </Box>
          }
        />
      ))}
      <Typography variant="body2" color="textSecondary">
        Рішення модераторів (заявка на верифікацію, приховування контенту) надходять завжди.
      </Typography>
    </Stack>
  )
}
