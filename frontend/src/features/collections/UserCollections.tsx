import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { usersApi } from '../../api/users'
import { CollectionGrid } from './CollectionGrid'

/** Вкладка профілю: лише публічні колекції — навіть у власному профілі, щоб бачити його очима інших. */
export function UserCollections({ userName, isMe }: { userName: string; isMe: boolean }) {
  const { data, isPending, isError, error } = useQuery({
    queryKey: ['collections', 'user', userName],
    queryFn: () => usersApi.collections(userName),
  })

  if (isPending) return <CircularProgress aria-label="Завантаження колекцій" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      {data.length === 0 ? (
        <Typography color="text.secondary">{isMe ? 'У вас немає публічних колекцій.' : 'Публічних колекцій поки немає.'}</Typography>
      ) : (
        <CollectionGrid collections={data} />
      )}
      {isMe && (
        <Button variant="outlined" component={RouterLink} to="/collections">
          Усі мої колекції
        </Button>
      )}
    </Stack>
  )
}
