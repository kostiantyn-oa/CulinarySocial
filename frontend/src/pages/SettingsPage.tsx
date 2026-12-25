import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { useSearchParams } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { AccountTab } from '../features/settings/AccountTab'
import { AppearanceTab } from '../features/settings/AppearanceTab'
import { DietTab } from '../features/settings/DietTab'
import { NotificationsTab } from '../features/settings/NotificationsTab'
import { ProfileTab } from '../features/settings/ProfileTab'

const TABS = [
  { value: 'profile', label: 'Профіль' },
  { value: 'diet', label: 'Харчовий профіль' },
  { value: 'account', label: 'Акаунт і безпека' },
  { value: 'notifications', label: 'Сповіщення' },
  { value: 'appearance', label: 'Вигляд' },
] as const

type TabValue = (typeof TABS)[number]['value']

/** /settings?tab=… — вкладка в URL, тож можна дати пряме посилання («Змінити можна в налаштуваннях»). */
export default function SettingsPage() {
  useDocumentTitle('Налаштування')
  const [params, setParams] = useSearchParams()
  const tab: TabValue = TABS.find((t) => t.value === params.get('tab'))?.value ?? 'profile'

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Налаштування
      </Typography>
      <Tabs value={tab} onChange={(_, value: TabValue) => setParams(value === 'profile' ? {} : { tab: value }, { replace: true })} variant="scrollable" allowScrollButtonsMobile>
        {TABS.map((t) => (
          <Tab key={t.value} value={t.value} label={t.label} />
        ))}
      </Tabs>
      <Box role="tabpanel">
        {tab === 'profile' && <ProfileTab />}
        {tab === 'diet' && <DietTab />}
        {tab === 'account' && <AccountTab />}
        {tab === 'notifications' && <NotificationsTab />}
        {tab === 'appearance' && <AppearanceTab />}
      </Box>
    </Stack>
  )
}
