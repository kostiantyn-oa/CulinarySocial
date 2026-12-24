import type { RefObject } from 'react'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogContentText from '@mui/material/DialogContentText'
import DialogTitle from '@mui/material/DialogTitle'
import { useBlocker } from 'react-router-dom'

interface LeaveEditorDialogProps {
  dirtyRef: RefObject<boolean>
  sessionKey: string
  /** true — збережено, можна виходити */
  onSave: () => Promise<boolean>
}

/** Перехід на іншу сторінку з незбереженими змінами. */
export function LeaveEditorDialog({ dirtyRef, sessionKey, onSave }: LeaveEditorDialogProps) {
  const blocker = useBlocker(({ currentLocation, nextLocation }) => {
    // заміна /new → /{id}/edit після першого збереження — це той самий редактор
    const sameEditor = (nextLocation.state as { editorSession?: string } | null)?.editorSession === sessionKey
    return dirtyRef.current && !sameEditor && currentLocation.pathname !== nextLocation.pathname
  })

  return (
    <Dialog open={blocker.state === 'blocked'} onClose={() => blocker.reset?.()}>
      <DialogTitle>Незбережені зміни</DialogTitle>
      <DialogContent>
        <DialogContentText>Якщо вийти зараз, останні зміни буде втрачено.</DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => blocker.reset?.()}>Залишитися</Button>
        <Button color="error" onClick={() => blocker.proceed?.()}>
          Вийти без збереження
        </Button>
        <Button
          variant="contained"
          onClick={async () => {
            if (await onSave()) blocker.proceed?.()
            else blocker.reset?.()
          }}
        >
          Зберегти й вийти
        </Button>
      </DialogActions>
    </Dialog>
  )
}
