import Button from '@mui/material/Button'
import { Link as RouterLink } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { StatusPage } from '../components/StatusPage'
import type { AccessLevel } from '../features/auth/types'

const TEXTS: Partial<Record<AccessLevel, string>> = {
  chef: 'Блог і сети меню ведуть лише верифіковані кухарі. Щоб отримати цей статус, подайте заявку.',
  moderator: 'Ця сторінка — лише для модераторів.',
  admin: 'Ця сторінка — лише для адміністраторів.',
}

/** Недостатня роль. Показується на місці сторінки: адреса лишається, тож після отримання ролі досить оновити. */
export default function ForbiddenPage({ access }: { access?: AccessLevel }) {
  useDocumentTitle('Доступ заборонено')
  return (
    <StatusPage code="403" title="Доступ заборонено" text={(access && TEXTS[access]) ?? 'Для цієї сторінки потрібна інша роль.'}>
      {access === 'chef' && (
        <Button variant="contained" component={RouterLink} to="/verification">
          Стати кухарем
        </Button>
      )}
      <Button variant={access === 'chef' ? 'outlined' : 'contained'} component={RouterLink} to="/">
        На головну
      </Button>
    </StatusPage>
  )
}
