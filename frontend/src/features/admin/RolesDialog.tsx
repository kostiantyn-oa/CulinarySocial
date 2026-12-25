import { useState, type FormEvent } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import FormControlLabel from '@mui/material/FormControlLabel'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import type { AdminUserDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'
import { EDITABLE_ROLES, ROLE_LABELS } from './adminLabels'

export function RolesDialog({ item, onClose }: { item: AdminUserDto; onClose: () => void }) {
  const notify = useNotify()
  const queryClient = useQueryClient()
  const { reloadUser } = useAuth()
  const [roles, setRoles] = useState(item.roles)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const losesAccess = item.isMe && item.roles.includes('Admin') && !roles.includes('Admin')

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await adminApi.setRoles(item.user.id, roles)
      notify('Ролі змінено.', { severity: 'success' })
      onClose()
      void queryClient.invalidateQueries({ queryKey: ['moderation', 'log'] })
      for (const key of ['users', 'chefs', 'recipes', 'home']) void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
      if (item.isMe) await reloadUser() // меню й доступ до сторінок залежать від ролей
      if (!losesAccess) void queryClient.invalidateQueries({ queryKey: ['admin'] })
    } catch (e) {
      setError(getErrorMessage(e))
      setBusy(false)
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <Box component="form" onSubmit={(e) => void submit(e)} sx={{ display: 'contents' }}>
        <DialogTitle sx={{ overflowWrap: 'anywhere' }}>Ролі: {item.user.displayName}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5}>
            {EDITABLE_ROLES.map(({ role, hint }) => (
              <FormControlLabel
                key={role}
                sx={{ alignItems: 'flex-start' }}
                control={
                  <Checkbox
                    sx={{ mt: -1 }}
                    checked={roles.includes(role)}
                    onChange={(e) => {
                      setRoles(e.target.checked ? [...roles, role] : roles.filter((r) => r !== role))
                      setError(null)
                    }}
                    slotProps={{ input: { 'aria-label': ROLE_LABELS[role] } }}
                  />
                }
                label={
                  <>
                    <Typography sx={{ fontWeight: 600 }}>{ROLE_LABELS[role]}</Typography>
                    <Typography variant="body2" color="textSecondary">
                      {hint}
                    </Typography>
                  </>
                }
              />
            ))}
            {losesAccess && <Alert severity="warning">Ви втратите доступ до адмін-панелі.</Alert>}
            {error && <Alert severity="error">{error}</Alert>}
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
