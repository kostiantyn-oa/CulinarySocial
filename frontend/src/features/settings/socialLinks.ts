import type { SocialLinkType } from '../../api/types'

export const SOCIAL_LINKS: { type: SocialLinkType; label: string; placeholder: string }[] = [
  { type: 'Instagram', label: 'Instagram', placeholder: 'https://instagram.com/…' },
  { type: 'YouTube', label: 'YouTube', placeholder: 'https://youtube.com/@…' },
  { type: 'TikTok', label: 'TikTok', placeholder: 'https://tiktok.com/@…' },
  { type: 'Facebook', label: 'Facebook', placeholder: 'https://facebook.com/…' },
  { type: 'Telegram', label: 'Telegram', placeholder: 'https://t.me/…' },
  { type: 'Website', label: 'Сайт', placeholder: 'https://…' },
]
