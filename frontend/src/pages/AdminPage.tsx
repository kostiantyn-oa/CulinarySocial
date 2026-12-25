import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { useSearchParams } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { AdminAssistant } from '../features/admin/AdminAssistant'
import { AdminDashboard } from '../features/admin/AdminDashboard'
import { AdminDictionaries } from '../features/admin/AdminDictionaries'
import { AdminUsers } from '../features/admin/AdminUsers'

const TABS = [
  { value: 'dashboard', label: 'Дашборд' },
  { value: 'users', label: 'Користувачі' },
  { value: 'dictionaries', label: 'Довідники' },
  { value: 'assistant', label: 'Culinary Assistant' },
]

/** /admin?tab=… — лише для адміністратора. */
export default function AdminPage() {
  const [params, setParams] = useSearchParams()
  const tab = TABS.find((t) => t.value === params.get('tab'))?.value ?? 'dashboard'
  useDocumentTitle('Адмін-панель')

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Адмін-панель
      </Typography>
      <Tabs
        value={tab}
        onChange={(_, value: string) => setParams(value === 'dashboard' ? {} : { tab: value }, { replace: true })}
        variant="scrollable"
        allowScrollButtonsMobile
        sx={{ borderBottom: 1, borderColor: 'divider' }}
      >
        {TABS.map(({ value, label }) => (
          <Tab key={value} value={value} label={label} />
        ))}
      </Tabs>
      {tab === 'dashboard' && <AdminDashboard />}
      {tab === 'users' && <AdminUsers />}
      {tab === 'dictionaries' && <AdminDictionaries />}
      {tab === 'assistant' && <AdminAssistant />}
    </Stack>
  )
}
