import { useState } from 'react'
import FlagOutlined from '@mui/icons-material/FlagOutlined'
import ShieldOutlined from '@mui/icons-material/ShieldOutlined'
import Button from '@mui/material/Button'
import { useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router-dom'
import type { ModerationTargetType } from '../../api/types'
import { isModerator } from '../auth/useCurrentUser'
import { useAuth } from '../auth/useAuth'
import { ReportDialog } from './ReportDialog'
import { ResolveDialog } from './ResolveDialog'
import { UserSanctionsDialog } from './UserSanctionsDialog'

interface ReportActionsProps {
  type: ModerationTargetType
  id: string
  /** Власний контент: на себе не скаржаться й себе не модерують */
  isOwn: boolean
  /** Дрібні текстові кнопки в рядку дій коментаря чи відгуку */
  compact?: boolean
  /** Після рішення модератора — оновити те, що на екрані */
  onModerated?: () => void
}

/** «Поскаржитися» для всіх, а для модератора натомість «Модерувати» (для профілю — «Санкції»). */
export function ReportActions({ type, id, isOwn, compact = false, onModerated }: ReportActionsProps) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  if (isOwn) return null

  const moderator = isModerator(user)
  const props = compact ? ({ size: 'small', color: 'inherit' } as const) : ({ variant: 'outlined' } as const)
  const icon = moderator ? <ShieldOutlined /> : <FlagOutlined />
  const close = () => setOpen(false)

  return (
    <>
      <Button
        {...props}
        startIcon={compact ? undefined : icon}
        onClick={() => {
          if (user) setOpen(true)
          else navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
        }}
      >
        {moderator ? (type === 'User' ? 'Санкції' : 'Модерувати') : 'Поскаржитися'}
      </Button>
      {open && !moderator && <ReportDialog type={type} id={id} onClose={close} />}
      {open && moderator && type === 'User' && <UserSanctionsDialog userId={id} onClose={close} />}
      {open && moderator && type !== 'User' && (
        <ResolveDialog
          type={type}
          id={id}
          hasReports={false}
          canSanction
          onClose={close}
          onDone={() => {
            void queryClient.invalidateQueries({ queryKey: ['moderation'] })
            onModerated?.()
          }}
        />
      )}
    </>
  )
}
