import { useState } from 'react'
import FavoriteBorderOutlined from '@mui/icons-material/FavoriteBorderOutlined'
import FavoriteOutlined from '@mui/icons-material/FavoriteOutlined'
import Button from '@mui/material/Button'
import { useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import type { LikeStateDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'

interface LikeToggleProps {
  isLiked: boolean
  likesCount: number
  request: (like: boolean) => Promise<LikeStateDto>
  /** Оновити кеш сторінки */
  onChanged: (state: LikeStateDto) => void
}

/**
 * Лайк рецепта, поста чи сету меню. Стан і лічильник змінюються одразу (оптимістично);
 * після відповіді беремо лічильник із сервера. Гостя веде на вхід.
 */
export function LikeToggle({ isLiked, likesCount, request, onChanged }: LikeToggleProps) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [state, setState] = useState<LikeStateDto>({ isLiked, likesCount })
  const [busy, setBusy] = useState(false)

  // дані сторінки перезавантажилися — підхоплюємо
  const [source, setSource] = useState({ isLiked, likesCount })
  if (source.isLiked !== isLiked || source.likesCount !== likesCount) {
    setSource({ isLiked, likesCount })
    setState({ isLiked, likesCount })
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
      const result = await request(next)
      setState(result)
      onChanged(result)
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
