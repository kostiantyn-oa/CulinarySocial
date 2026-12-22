import FacebookOutlined from '@mui/icons-material/FacebookOutlined'
import Instagram from '@mui/icons-material/Instagram'
import LanguageOutlined from '@mui/icons-material/LanguageOutlined'
import MusicNoteOutlined from '@mui/icons-material/MusicNoteOutlined'
import Telegram from '@mui/icons-material/Telegram'
import YouTube from '@mui/icons-material/YouTube'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Tooltip from '@mui/material/Tooltip'
import type { ReactElement } from 'react'
import type { SocialLinkDto, SocialLinkType } from '../../api/types'

const ICONS: Record<SocialLinkType, { icon: ReactElement; label: string }> = {
  Instagram: { icon: <Instagram />, label: 'Instagram' },
  YouTube: { icon: <YouTube />, label: 'YouTube' },
  TikTok: { icon: <MusicNoteOutlined />, label: 'TikTok' },
  Facebook: { icon: <FacebookOutlined />, label: 'Facebook' },
  Telegram: { icon: <Telegram />, label: 'Telegram' },
  Website: { icon: <LanguageOutlined />, label: 'Сайт' },
}

/** Посилання відкриваються в новій вкладці без передачі адреси нашої сторінки (noreferrer). */
export function SocialLinks({ links }: { links: SocialLinkDto[] }) {
  if (links.length === 0) return null
  return (
    <Stack direction="row" spacing={0.5}>
      {links.map((link) => (
        <Tooltip key={link.type} title={ICONS[link.type].label}>
          <IconButton component="a" href={link.url} target="_blank" rel="noopener noreferrer nofollow" aria-label={ICONS[link.type].label} size="small">
            {ICONS[link.type].icon}
          </IconButton>
        </Tooltip>
      ))}
    </Stack>
  )
}
