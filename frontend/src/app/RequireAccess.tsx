import { Outlet } from 'react-router-dom'
import type { AccessLevel } from '../features/auth/types'

/**
 * Захист групи маршрутів за рівнем доступу.
 * Етап 1: лише позначає групу (автентифікації ще немає) і пропускає всіх.
 * Етап 2: гість → /login?returnUrl=..., недостатня роль → /403.
 */
export function RequireAccess({ access }: { access: AccessLevel }) {
  void access
  return <Outlet />
}
