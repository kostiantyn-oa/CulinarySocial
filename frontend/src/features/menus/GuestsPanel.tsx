import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import AddShoppingCartOutlined from '@mui/icons-material/AddShoppingCartOutlined'
import RemoveOutlined from '@mui/icons-material/RemoveOutlined'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import IconButton from '@mui/material/IconButton'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { shoppingListApi } from '../../api/shoppingList'
import { useNotify } from '../../components/notify/useNotify'
import { plural } from '../../lib/plural'
import { useAuth } from '../auth/useAuth'
import { dishes, guestsGenitive } from './menuLabels'

export const MIN_GUESTS = 1
export const MAX_GUESTS = 100

interface GuestsPanelProps {
  menuId: string
  guests: number
  onChange: (guests: number) => void
  /** Чернетку до списку покупок не додати */
  canShop: boolean
}

/** Кількість гостей для всього сету й «Сформувати список покупок». */
export function GuestsPanel({ menuId, guests, onChange, canShop }: GuestsPanelProps) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [text, setText] = useState<string | null>(null) // поки друкують — може бути порожнім
  const [busy, setBusy] = useState(false)
  const [added, setAdded] = useState(false)

  const change = (value: number) => onChange(Math.min(MAX_GUESTS, Math.max(MIN_GUESTS, value)))

  const shop = async () => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    setBusy(true)
    try {
      const { addedCount, recipesCount } = await shoppingListApi.addMenu({ menuSetId: menuId, guests })
      notify(
        `До списку покупок додано ${addedCount} ${plural(addedCount, ['інгредієнт', 'інгредієнти', 'інгредієнтів'])}: ${dishes(recipesCount)} на ${guestsGenitive(guests)}.`,
        { severity: 'success' },
      )
      setAdded(true)
      void queryClient.invalidateQueries({ queryKey: ['shopping-list'] })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card sx={{ position: { md: 'sticky' }, top: { md: 88 }, displayPrint: 'none' }}>
      <CardContent>
        <Stack spacing={2}>
          <Typography variant="h6" component="h2">
            Скільки гостей?
          </Typography>
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
            <IconButton onClick={() => change(guests - 1)} disabled={guests <= MIN_GUESTS} aria-label="Менше гостей">
              <RemoveOutlined />
            </IconButton>
            <TextField
              size="small"
              value={text ?? guests}
              onChange={(e) => {
                const digits = e.target.value.replace(/\D/g, '').slice(0, 3)
                setText(digits)
                if (Number(digits) >= MIN_GUESTS) change(Number(digits))
              }}
              onBlur={() => setText(null)}
              sx={{ width: 80 }}
              slotProps={{ htmlInput: { inputMode: 'numeric', 'aria-label': 'Кількість гостей', style: { textAlign: 'center' } } }}
            />
            <IconButton onClick={() => change(guests + 1)} disabled={guests >= MAX_GUESTS} aria-label="Більше гостей">
              <AddOutlined />
            </IconButton>
          </Stack>
          <Typography variant="body2" color="textSecondary">
            Кожна страва — по порції на гостя. Кількості інгредієнтів перераховуються для всього сету.
          </Typography>
          {canShop && (
            <Button variant="contained" startIcon={<AddShoppingCartOutlined />} onClick={() => void shop()} disabled={busy}>
              Сформувати список покупок
            </Button>
          )}
          {added && (
            <Link component={RouterLink} to="/shopping-list" underline="hover" sx={{ textAlign: 'center' }}>
              Відкрити список покупок
            </Link>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
