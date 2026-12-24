import Chip from '@mui/material/Chip'
import type { ContentStatus } from '../../api/types'
import { STATUS_LABELS } from '../recipes/labels'

export function StatusChip({ status }: { status: ContentStatus }) {
  return (
    <Chip
      size="small"
      label={STATUS_LABELS[status]}
      color={status === 'Published' ? 'primary' : status === 'Hidden' ? 'warning' : 'default'}
      variant={status === 'Draft' ? 'outlined' : 'filled'}
    />
  )
}
