import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { collectionsApi } from '../api/collections'
import { getErrorMessage } from '../api/problem'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useNotify } from '../components/notify/useNotify'
import { useAuth } from '../features/auth/useAuth'
import { CollectionDialog } from '../features/collections/CollectionDialog'
import { CollectionGrid } from '../features/collections/CollectionGrid'
import { SavedMenus } from '../features/menus/MenuLists'

/** «Мої колекції»: «Збережене» першим, далі власні, внизу — збережені сети меню. Редагування й видалення — на сторінці колекції. */
export default function MyCollectionsPage() {
  const { user } = useAuth()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [creating, setCreating] = useState(false)
  useDocumentTitle('Мої колекції')

  const { data, isPending, isError, error } = useQuery({
    queryKey: ['collections', 'mine', { user: user?.id ?? null }],
    queryFn: () => collectionsApi.mine(),
  })

  return (
    <Stack spacing={3}>
      <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4" component="h1">
          Мої колекції
        </Typography>
        <Button variant="contained" startIcon={<AddOutlined />} onClick={() => setCreating(true)}>
          Нова колекція
        </Button>
      </Stack>

      {isPending && <CircularProgress aria-label="Завантаження колекцій" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && <CollectionGrid collections={data} showVisibility />}

      <Stack component="section" spacing={2} sx={{ pt: 2 }}>
        <Typography variant="h5" component="h2">
          Збережені сети меню
        </Typography>
        <SavedMenus />
      </Stack>

      {creating && (
        <CollectionDialog
          onClose={() => setCreating(false)}
          onSaved={(collection) => {
            notify(`Колекцію «${collection.name}» створено.`, { severity: 'success' })
            void queryClient.invalidateQueries({ queryKey: ['collections'] })
          }}
        />
      )}
    </Stack>
  )
}
