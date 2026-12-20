import { useCallback, useState, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Snackbar from '@mui/material/Snackbar'
import { NotifyContext, type Notify, type NotifyOptions } from './NotifyContext'

interface Message extends NotifyOptions {
  key: number
  text: string
}

/** Один Snackbar на застосунок: нове повідомлення замінює попереднє. */
export function NotifyProvider({ children }: { children: ReactNode }) {
  const [message, setMessage] = useState<Message | null>(null)
  const [open, setOpen] = useState(false)

  const notify = useCallback<Notify>((text, options) => {
    setMessage({ key: Date.now(), text, ...options })
    setOpen(true)
  }, [])

  const close = () => setOpen(false)

  return (
    <NotifyContext.Provider value={notify}>
      {children}
      <Snackbar
        key={message?.key}
        open={open}
        onClose={(_, reason) => {
          if (reason !== 'clickaway') close()
        }}
        autoHideDuration={message?.autoHideDuration === undefined ? 6000 : message.autoHideDuration}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
        sx={{ displayPrint: 'none' }}
      >
        <Alert
          onClose={close}
          severity={message?.severity ?? 'info'}
          variant="filled"
          sx={{ width: '100%', alignItems: 'center' }}
          action={
            message?.action ? (
              <Button
                color="inherit"
                size="small"
                onClick={() => {
                  message.action?.onClick()
                  close()
                }}
              >
                {message.action.label}
              </Button>
            ) : undefined
          }
        >
          {message?.text}
        </Alert>
      </Snackbar>
    </NotifyContext.Provider>
  )
}
