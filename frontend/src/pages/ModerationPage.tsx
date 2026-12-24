import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { VerificationQueue } from '../features/moderation/VerificationQueue'

/** /moderation. Зараз — заявки на верифікацію; скарги, інгредієнти й журнал додадуться на етапі 10. */
export default function ModerationPage() {
  useDocumentTitle('Панель модерації')
  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Панель модерації
      </Typography>
      <Tabs value="verification" sx={{ borderBottom: 1, borderColor: 'divider' }}>
        <Tab value="verification" label="Верифікація" />
      </Tabs>
      <VerificationQueue />
    </Stack>
  )
}
