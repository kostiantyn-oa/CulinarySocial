import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import ArrowDropDown from '@mui/icons-material/ArrowDropDown'
import BookmarkBorderOutlined from '@mui/icons-material/BookmarkBorderOutlined'
import BookmarkOutlined from '@mui/icons-material/BookmarkOutlined'
import Button from '@mui/material/Button'
import ButtonGroup from '@mui/material/ButtonGroup'
import Checkbox from '@mui/material/Checkbox'
import CircularProgress from '@mui/material/CircularProgress'
import Divider from '@mui/material/Divider'
import ListItemIcon from '@mui/material/ListItemIcon'
import ListItemText from '@mui/material/ListItemText'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import { collectionsApi } from '../../api/collections'
import { getErrorMessage } from '../../api/problem'
import type { CollectionSummaryDto, RecipeDetailDto, SaveStateDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'
import { CollectionDialog } from './CollectionDialog'

/**
 * «Зберегти»: один клік кладе рецепт у «Збережене», стрілка відкриває меню з усіма колекціями.
 * Уже збережений рецепт: клік теж відкриває меню — щоб випадково не прибрати його звідусіль.
 */
export function SaveButton({ recipe }: { recipe: RecipeDetailDto }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const [creating, setCreating] = useState(false)
  const [busy, setBusy] = useState(false)

  const query = {
    queryKey: ['collections', 'mine', { recipeId: recipe.id, user: user?.id ?? null }],
    queryFn: () => collectionsApi.mine(recipe.id),
  }
  const { data: collections, isError, error } = useQuery({ ...query, enabled: Boolean(anchor) && Boolean(user) })

  const requireUser = () => {
    if (user) return true
    navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
    return false
  }

  const applyState = (state: SaveStateDto) => {
    queryClient.setQueryData<RecipeDetailDto>(['recipes', 'detail', recipe.slug], (old) =>
      old ? { ...old, isSavedByMe: state.isSaved, savesCount: state.savesCount } : old,
    )
    void queryClient.invalidateQueries({ queryKey: ['collections'] })
    for (const key of ['feed', 'home']) {
      void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
    }
  }

  const run = async (action: () => Promise<SaveStateDto>, success?: string) => {
    setBusy(true)
    try {
      applyState(await action())
      if (success) notify(success, { severity: 'success' })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  const quickSave = () =>
    run(async () => {
      const mine = await queryClient.fetchQuery(query)
      const saved = mine.find((c) => c.isDefault)
      if (!saved) throw new Error('Не вдалося знайти колекцію «Збережене».')
      return collectionsApi.addRecipe(saved.id, recipe.id)
    }, 'Рецепт додано до «Збереженого».')

  const toggle = (collection: CollectionSummaryDto) =>
    run(() =>
      collection.containsRecipe ? collectionsApi.removeRecipe(collection.id, recipe.id) : collectionsApi.addRecipe(collection.id, recipe.id),
    )

  return (
    <>
      <ButtonGroup variant={recipe.isSavedByMe ? 'contained' : 'outlined'} disabled={busy}>
        <Button
          startIcon={recipe.isSavedByMe ? <BookmarkOutlined /> : <BookmarkBorderOutlined />}
          onClick={(e) => {
            if (!requireUser()) return
            if (recipe.isSavedByMe) setAnchor(e.currentTarget)
            else void quickSave()
          }}
        >
          {recipe.isSavedByMe ? 'Збережено' : 'Зберегти'}
          {recipe.savesCount > 0 ? ` · ${recipe.savesCount}` : ''}
        </Button>
        <Button
          size="small"
          aria-label="Обрати колекції"
          aria-haspopup="menu"
          onClick={(e) => {
            if (requireUser()) setAnchor(e.currentTarget)
          }}
          sx={{ px: 0.5 }}
        >
          <ArrowDropDown />
        </Button>
      </ButtonGroup>

      <Menu anchorEl={anchor} open={Boolean(anchor)} onClose={() => setAnchor(null)} slotProps={{ paper: { sx: { maxHeight: 360, minWidth: 240 } } }}>
        {isError && <MenuItem disabled>{getErrorMessage(error)}</MenuItem>}
        {!collections && !isError && (
          <MenuItem disabled>
            <CircularProgress size={20} aria-label="Завантаження колекцій" />
          </MenuItem>
        )}
        {collections?.map((collection) => (
          <MenuItem key={collection.id} role="menuitemcheckbox" aria-checked={collection.containsRecipe} onClick={() => void toggle(collection)} disabled={busy} dense>
            <ListItemIcon>
              <Checkbox edge="start" checked={collection.containsRecipe} tabIndex={-1} disableRipple size="small" sx={{ py: 0 }} />
            </ListItemIcon>
            <ListItemText primary={collection.name} slotProps={{ primary: { noWrap: true, sx: { maxWidth: 260 } } }} />
          </MenuItem>
        ))}
        <Divider />
        <MenuItem
          dense
          onClick={() => {
            setAnchor(null)
            setCreating(true)
          }}
        >
          <ListItemIcon>
            <AddOutlined fontSize="small" />
          </ListItemIcon>
          Нова колекція
        </MenuItem>
      </Menu>

      {creating && (
        <CollectionDialog
          onClose={() => setCreating(false)}
          onSaved={(collection) => run(() => collectionsApi.addRecipe(collection.id, recipe.id), `Рецепт додано до «${collection.name}».`)}
        />
      )}
    </>
  )
}
