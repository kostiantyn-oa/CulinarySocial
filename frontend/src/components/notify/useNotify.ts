import { useContext } from 'react'
import { NotifyContext } from './NotifyContext'

/** Коротке ненав'язливе повідомлення внизу екрана (MUI Snackbar). */
export function useNotify() {
  const notify = useContext(NotifyContext)
  if (!notify) {
    throw new Error('useNotify має використовуватися всередині NotifyProvider')
  }
  return notify
}
