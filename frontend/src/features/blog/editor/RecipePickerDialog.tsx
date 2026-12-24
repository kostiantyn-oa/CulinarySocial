import { useState } from 'react'
import CheckOutlined from '@mui/icons-material/CheckOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Alert from '@mui/material/Alert'
import Avatar from '@mui/material/Avatar'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import List from '@mui/material/List'
import ListItemAvatar from '@mui/material/ListItemAvatar'
import ListItemButton from '@mui/material/ListItemButton'
import ListItemText from '@mui/material/ListItemText'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { getErrorMessage } from '../../../api/problem'
import { recipesApi } from '../../../api/recipes'
import type { RecipeCardDto } from '../../../api/types'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { useCurrentUser } from '../../auth/useCurrentUser'

const LIMIT = 12

interface RecipePickerDialogProps {
  onClose: () => void
  onPick: (recipe: RecipeCardDto) => void
  title?: string
  /** Уже додані: вікно не закривається після вибору, тож можна додати кілька рецептів підряд */
  pickedIds?: string[]
}

/** Вибір опублікованого рецепта: спершу — свої, за пошуком — будь-які. */
export function RecipePickerDialog({ onClose, onPick, title = 'Вибрати рецепт', pickedIds }: RecipePickerDialogProps) {
  const user = useCurrentUser()
  const [text, setText] = useState('')
  const q = useDebouncedValue(text.trim(), 300)
  const params = q ? { q, pageSize: LIMIT } : { author: user?.userName, pageSize: LIMIT }

  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['recipes', 'catalog', params],
    queryFn: ({ signal }) => recipesApi.catalog(params, signal),
    placeholderData: keepPreviousData,
  })

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>{title}</DialogTitle>
      <DialogContent sx={{ minHeight: 360 }}>
        <TextField autoFocus fullWidth type="search" label="Пошук за назвою" value={text} onChange={(e) => setText(e.target.value)} sx={{ mt: 1, mb: 2 }} />
        <Typography variant="subtitle2" color="textSecondary">
          {q ? 'Знайдені рецепти' : 'Ваші опубліковані рецепти'}
        </Typography>
        {isPending && <CircularProgress size={28} sx={{ mt: 2 }} aria-label="Завантаження рецептів" />}
        {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
        {data?.items.length === 0 && <Typography sx={{ mt: 2 }}>{q ? 'Нічого не знайдено.' : 'Своїх опублікованих рецептів ще немає — скористайтеся пошуком.'}</Typography>}
        <List sx={{ opacity: isFetching ? 0.6 : 1 }}>
          {data?.items.map((recipe) => (
            <ListItemButton key={recipe.id} onClick={() => onPick(recipe)} disabled={pickedIds?.includes(recipe.id)}>
              <ListItemAvatar>
                <Avatar variant="rounded" src={recipe.cover?.url} alt="">
                  <RestaurantOutlined />
                </Avatar>
              </ListItemAvatar>
              <ListItemText primary={recipe.title} secondary={recipe.author.displayName} />
              {pickedIds?.includes(recipe.id) && <CheckOutlined aria-label="Уже додано" />}
            </ListItemButton>
          ))}
        </List>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{pickedIds ? 'Готово' : 'Скасувати'}</Button>
      </DialogActions>
    </Dialog>
  )
}
