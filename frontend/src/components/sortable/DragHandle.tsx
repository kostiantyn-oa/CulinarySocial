import type { HTMLAttributes, Ref } from 'react'
import DragIndicatorOutlined from '@mui/icons-material/DragIndicatorOutlined'
import IconButton from '@mui/material/IconButton'

interface DragHandleProps extends Omit<HTMLAttributes<HTMLButtonElement>, 'color'> {
  ref: Ref<HTMLButtonElement> | ((element: HTMLElement | null) => void)
  label: string
}

export function DragHandle({ label, ...props }: DragHandleProps) {
  return (
    <IconButton {...props} aria-label={label} title={label} size="small" sx={{ cursor: 'grab', touchAction: 'none' }}>
      <DragIndicatorOutlined fontSize="small" />
    </IconButton>
  )
}
