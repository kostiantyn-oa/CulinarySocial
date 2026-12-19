import type { CurrentUser } from './types'

/**
 * Поточний користувач. Етап 1: завжди гість (null).
 * На етапі 2 значення братиметься з AuthProvider (GET /api/auth/me).
 */
export function useCurrentUser(): CurrentUser | null {
  return null
}

export function hasRole(user: CurrentUser | null, role: CurrentUser['roles'][number]) {
  return user?.roles.includes(role) ?? false
}
