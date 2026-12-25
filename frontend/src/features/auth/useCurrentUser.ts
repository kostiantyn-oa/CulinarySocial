import type { CurrentUser, Role } from './types'
import { useAuth } from './useAuth'

/** Поточний користувач або null для гостя (і поки сесія відновлюється). */
export function useCurrentUser(): CurrentUser | null {
  return useAuth().user
}

export function hasRole(user: CurrentUser | null, role: Role) {
  return user?.roles.includes(role) ?? false
}

/** Адміністратор має всі можливості модератора. */
export function isModerator(user: CurrentUser | null) {
  return hasRole(user, 'Moderator') || hasRole(user, 'Admin')
}
