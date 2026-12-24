import { useState } from 'react'
import Button, { type ButtonProps } from '@mui/material/Button'
import { useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { usersApi } from '../../api/users'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'

interface FollowButtonProps {
  userId: string
  isFollowing: boolean
  size?: ButtonProps['size']
}

/**
 * «Підписатися / Ви підписані». Стан змінюється одразу (оптимістично), а при помилці — повертається.
 * Гостя веде на вхід і назад на цю сторінку.
 */
export function FollowButton({ userId, isFollowing, size = 'medium' }: FollowButtonProps) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [following, setFollowing] = useState(isFollowing)
  const [busy, setBusy] = useState(false)
  const [hover, setHover] = useState(false)

  // проп змінився (новий профіль, перезавантаження) — підхоплюємо
  const [lastProp, setLastProp] = useState(isFollowing)
  if (isFollowing !== lastProp) {
    setLastProp(isFollowing)
    setFollowing(isFollowing)
  }

  if (user?.id === userId) return null

  const toggle = async () => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    const next = !following
    setFollowing(next)
    setBusy(true)
    try {
      await (next ? usersApi.follow(userId) : usersApi.unfollow(userId))
      void queryClient.invalidateQueries({ queryKey: ['users'] })
      // Стрічка, головна й сторінки рецептів оновляться при наступному відкритті, а не «стрибнуть» зараз
      for (const key of ['feed', 'home', 'recipes', 'posts', 'menus']) {
        void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
      }
    } catch (e) {
      setFollowing(!next)
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Button
      size={size}
      variant={following ? 'outlined' : 'contained'}
      color={following && hover ? 'error' : 'primary'}
      onClick={() => void toggle()}
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      disabled={busy}
      aria-pressed={following}
      sx={{ minWidth: 150, whiteSpace: 'nowrap' }}
    >
      {following ? (hover ? 'Відписатися' : 'Ви підписані') : 'Підписатися'}
    </Button>
  )
}
