import { useState } from 'react'
import { getErrorMessage } from '../../api/problem'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { useNotify } from '../../components/notify/useNotify'
import { useDictionaryChanged } from './useDictionaryChanged'

interface DeleteRecordDialogProps {
  name: string
  text: string
  onDelete: () => Promise<void>
  onClose: () => void
}

/** Видалення запису довідника. Якщо запис уже використано, сервер відмовить — покажемо чому. */
export function DeleteRecordDialog({ name, text, onDelete, onClose }: DeleteRecordDialogProps) {
  const notify = useNotify()
  const onChanged = useDictionaryChanged()
  const [busy, setBusy] = useState(false)

  const confirm = async () => {
    setBusy(true)
    try {
      await onDelete()
      notify('Запис видалено.', { severity: 'success' })
      onChanged()
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    }
    onClose()
  }

  return <ConfirmDialog open title={`Видалити «${name}»?`} text={text} confirmLabel="Видалити" busy={busy} onConfirm={() => void confirm()} onClose={onClose} />
}
