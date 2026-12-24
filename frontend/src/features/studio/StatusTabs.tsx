import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import type { ContentStatus, StatusCountsDto } from '../../api/types'

const TABS: { value: ContentStatus | 'all'; label: string; count: keyof StatusCountsDto }[] = [
  { value: 'all', label: 'Усі', count: 'all' },
  { value: 'Draft', label: 'Чернетки', count: 'draft' },
  { value: 'Published', label: 'Опубліковані', count: 'published' },
  { value: 'Hidden', label: 'Приховані', count: 'hidden' },
]

interface StatusTabsProps {
  status: ContentStatus | undefined
  counts: StatusCountsDto | undefined
  onChange: (status: ContentStatus | undefined) => void
}

export function StatusTabs({ status, counts, onChange }: StatusTabsProps) {
  return (
    <Tabs value={status ?? 'all'} onChange={(_, value: ContentStatus | 'all') => onChange(value === 'all' ? undefined : value)} variant="scrollable" allowScrollButtonsMobile>
      {TABS.map((tab) => (
        <Tab key={tab.value} value={tab.value} label={counts ? `${tab.label} (${counts[tab.count]})` : tab.label} />
      ))}
    </Tabs>
  )
}
