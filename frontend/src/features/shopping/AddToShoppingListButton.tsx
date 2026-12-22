import { useState } from 'react'
import AddShoppingCartOutlined from '@mui/icons-material/AddShoppingCartOutlined'
import Button from '@mui/material/Button'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { shoppingListApi } from '../../api/shoppingList'
import { useNotify } from '../../components/notify/useNotify'
import { plural } from '../../lib/plural'
import { useAuth } from '../auth/useAuth'

interface AddToShoppingListButtonProps {
  recipeId: string
  /** Порції з перемикача — кількості перерахує бекенд */
  servings: number
  /** Рядки з галочкою «вже є» — не додаються */
  excludedItemIds: string[]
}

/** «До списку покупок» — в панелі інгредієнтів, поруч із порціями й галочками, від яких залежить. */
export function AddToShoppingListButton({ recipeId, servings, excludedItemIds }: AddToShoppingListButtonProps) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [busy, setBusy] = useState(false)
  const [added, setAdded] = useState(false)

  const add = async () => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    setBusy(true)
    try {
      const { addedCount } = await shoppingListApi.addRecipe({ recipeId, servings, excludedItemIds })
      if (addedCount === 0) {
        notify('Усі інгредієнти позначено «вже є» — купувати нічого.', { severity: 'info' })
        return
      }
      notify(`До списку покупок додано ${addedCount} ${plural(addedCount, ['інгредієнт', 'інгредієнти', 'інгредієнтів'])}.`, { severity: 'success' })
      setAdded(true)
      void queryClient.invalidateQueries({ queryKey: ['shopping-list'] })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Stack spacing={1} sx={{ displayPrint: 'none' }}>
      <Button variant="outlined" startIcon={<AddShoppingCartOutlined />} onClick={() => void add()} disabled={busy}>
        До списку покупок
      </Button>
      {added ? (
        <Link component={RouterLink} to="/shopping-list" underline="hover" sx={{ textAlign: 'center' }}>
          Відкрити список покупок
        </Link>
      ) : (
        <Typography variant="caption" color="text.secondary" sx={{ textAlign: 'center' }}>
          Позначте галочкою те, що вже є вдома, — воно не потрапить до списку.
        </Typography>
      )}
    </Stack>
  )
}
