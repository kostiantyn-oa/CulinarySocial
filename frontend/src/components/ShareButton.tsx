import ShareOutlined from '@mui/icons-material/ShareOutlined'
import Button from '@mui/material/Button'
import { useNotify } from './notify/useNotify'

/** «Поділитися»: системне вікно на телефоні, копіювання посилання — на комп'ютері. */
export function ShareButton({ title }: { title: string }) {
  const notify = useNotify()

  const share = async () => {
    const url = window.location.href
    try {
      if (navigator.share) {
        await navigator.share({ title, url })
      } else {
        await navigator.clipboard.writeText(url)
        notify('Посилання скопійовано.', { severity: 'success' })
      }
    } catch {
      // користувач закрив вікно «Поділитися» — це не помилка
    }
  }

  return (
    <Button variant="outlined" startIcon={<ShareOutlined />} onClick={() => void share()}>
      Поділитися
    </Button>
  )
}
