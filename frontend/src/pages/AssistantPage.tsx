import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { DescriptionSearch } from '../features/assistant/DescriptionSearch'
import { LeftoversSearch } from '../features/assistant/LeftoversSearch'
import { PhotoSearch } from '../features/assistant/PhotoSearch'
import { useAuth } from '../features/auth/useAuth'

const TABS = [
  { value: 'description', label: 'За описом', needsAuth: true },
  { value: 'leftovers', label: 'За залишками', needsAuth: false },
  { value: 'photo', label: 'За фото', needsAuth: true },
] as const

/** «Що приготувати?» — вкладки в URL. ШІ (опис, фото) — для авторизованих; пошук за залишками — для всіх. */
export default function AssistantPage() {
  useDocumentTitle('Що приготувати?')
  const { status } = useAuth()
  const [searchParams, setSearchParams] = useSearchParams()

  if (status === 'loading') return <CircularProgress aria-label="Завантаження" />

  // Без вкладки в адресі гість потрапляє туди, де може одразу шукати
  const tab = TABS.find((t) => t.value === searchParams.get('tab')) ?? (status === 'guest' ? TABS[1] : TABS[0])
  const locked = tab.needsAuth && status === 'guest'

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Що приготувати?
      </Typography>
      <Tabs
        value={tab.value}
        onChange={(_, value: string) => {
          // інші параметри лишаються: повернувшись на вкладку, користувач бачить свій попередній пошук
          const params = new URLSearchParams(searchParams)
          params.set('tab', value)
          setSearchParams(params)
        }}
        variant="scrollable"
        sx={{ borderBottom: 1, borderColor: 'divider' }}
      >
        {TABS.map((t) => (
          <Tab key={t.value} value={t.value} label={t.label} id={`search-tab-${t.value}`} aria-controls="search-panel" />
        ))}
      </Tabs>
      <Box role="tabpanel" id="search-panel" aria-labelledby={`search-tab-${tab.value}`}>
        {locked ? (
          <Alert
            severity="info"
            action={
              <Button color="inherit" size="small" component={RouterLink} to={`/login?returnUrl=${encodeURIComponent(`/assistant?tab=${tab.value}`)}`}>
                Увійти
              </Button>
            }
          >
            Цей пошук використовує Culinary Assistant і доступний після входу. Пошук за залишками працює без акаунта.
          </Alert>
        ) : tab.value === 'description' ? (
          <DescriptionSearch />
        ) : tab.value === 'photo' ? (
          <PhotoSearch />
        ) : (
          <LeftoversSearch />
        )}
      </Box>
    </Stack>
  )
}
