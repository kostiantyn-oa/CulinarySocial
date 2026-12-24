import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import type { TagCountDto } from '../api/types'

interface TagFilterProps {
  tags: TagCountDto[]
  selected: string | undefined
  onSelect: (slug: string | undefined) => void
}

/** Фільтр за тегом над списком (блог, сети меню). Немає тегів — нічого не показуємо. */
export function TagFilter({ tags, selected, onSelect }: TagFilterProps) {
  if (tags.length === 0) return null
  return (
    <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }} role="group" aria-label="Теги">
      <Chip label="Усі" clickable color={selected ? 'default' : 'primary'} variant={selected ? 'outlined' : 'filled'} onClick={() => onSelect(undefined)} aria-pressed={!selected} />
      {tags.map((t) => (
        <Chip
          key={t.slug}
          label={`#${t.name} (${t.count})`}
          clickable
          color={t.slug === selected ? 'primary' : 'default'}
          variant={t.slug === selected ? 'filled' : 'outlined'}
          onClick={() => onSelect(t.slug)}
          aria-pressed={t.slug === selected}
        />
      ))}
    </Stack>
  )
}
