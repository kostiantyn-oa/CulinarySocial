import { createContext } from 'react'
import type { AlertColor } from '@mui/material/Alert'

export interface NotifyOptions {
  severity?: AlertColor
  /** Кнопка дії в повідомленні, наприклад «Налаштування» */
  action?: { label: string; onClick: () => void }
  /** мс; null — не зникає саме */
  autoHideDuration?: number | null
}

export type Notify = (message: string, options?: NotifyOptions) => void

export const NotifyContext = createContext<Notify | null>(null)
