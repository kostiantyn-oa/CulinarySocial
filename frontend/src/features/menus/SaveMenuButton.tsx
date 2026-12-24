import { useState } from 'react'
import BookmarkBorderOutlined from '@mui/icons-material/BookmarkBorderOutlined'
import BookmarkOutlined from '@mui/icons-material/BookmarkOutlined'
import Button from '@mui/material/Button'
import { useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import { menusApi } from '../../api/menus'
import { getErrorMessage } from '../../api/problem'
import type { MenuSetDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'

/** «Зберегти» одним кліком: сет з'являється в «Моїх колекціях». Гостя веде на вхід. */
export function SaveMenuButton({ menu }: { menu: MenuSetDto }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [busy, setBusy] = useState(false)
  const isSaved = menu.isSavedByMe

  const toggle = async () => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    setBusy(true)
    try {
      const result = await (isSaved ? menusApi.unsave(menu.id) : menusApi.save(menu.id))
      queryClient.setQueryData<MenuSetDto>(['menus', 'detail', menu.slug], (old) =>
        old ? { ...old, isSavedByMe: result.isSaved, savesCount: result.savesCount } : old,
      )
      void queryClient.invalidateQueries({ queryKey: ['menus', 'saved'] })
      if (result.isSaved) {
        notify('Сет збережено.', { severity: 'success', action: { label: 'Мої колекції', onClick: () => navigate('/collections') } })
      }
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Button
      variant={isSaved ? 'contained' : 'outlined'}
      startIcon={isSaved ? <BookmarkOutlined /> : <BookmarkBorderOutlined />}
      onClick={() => void toggle()}
      disabled={busy}
      aria-pressed={isSaved}
    >
      {isSaved ? 'Збережено' : 'Зберегти'}
    </Button>
  )
}
