import { useState } from 'react'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import FavoriteOutlined from '@mui/icons-material/FavoriteOutlined'
import Button from '@mui/material/Button'
import { useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../../api/problem'
import { recipesApi } from '../../../api/recipes'
import type { RecipeDetailDto } from '../../../api/types'
import { useNotify } from '../../../components/notify/useNotify'
import { useAuth } from '../../auth/useAuth'

/**
 * Лайк рецепта («сподобалося»). Стан і лічильник змінюються одразу (оптимістично);
 * після відповіді беремо лічильник із сервера. Гостя веде на вхід.
 */
export function LikeButton({ recipe }: { recipe: RecipeDetailDto }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [state, setState] = useState({ isLiked: recipe.isLikedByMe, likesCount: recipe.likesCount })
  const [busy, setBusy] = useState(false)

  // рецепт перезавантажився (інший slug, оновлення) — підхоплюємо
  const [source, setSource] = useState(recipe)
  if (source !== recipe) {
    setSource(recipe)
    setState({ isLiked: recipe.isLikedByMe, likesCount: recipe.likesCount })
  }

  const toggle = async () => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    const previous = state
    const next = !state.isLiked
    setState({ isLiked: next, likesCount: Math.max(0, state.likesCount + (next ? 1 : -1)) })
    setBusy(true)
    try {
      const result = await (next ? recipesApi.like(recipe.id) : recipesApi.unlike(recipe.id))
      setState(result)
      queryClient.setQueryData<RecipeDetailDto>(['recipes', 'detail', recipe.slug], (old) =>
        old ? { ...old, isLikedByMe: result.isLiked, likesCount: result.likesCount } : old,
      )
      for (const key of ['feed', 'home']) {
        void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
      }
    } catch (e) {
      setState(previous)
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Button
      variant={state.isLiked ? 'contained' : 'outlined'}
      color={state.isLiked ? 'error' : 'primary'}
      startIcon={state.isLiked ? <FavoriteOutlined /> : <FavoriteBorderOutlined />}
      onClick={() => void toggle()}
      disabled={busy}
      aria-pressed={state.isLiked}
      aria-label={state.isLiked ? 'Прибрати лайк' : 'Подобається'}
    >
      {state.likesCount > 0 ? state.likesCount : 'Подобається'}
    </Button>
  )
}
