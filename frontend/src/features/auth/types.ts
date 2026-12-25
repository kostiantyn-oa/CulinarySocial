import type { Role, UserResponse } from '../../api/types'

export type { Role }

/** Поточний користувач — те, що повертає GET /api/auth/me. */
export type CurrentUser = UserResponse

/** Рівні доступу до сторінок з карти сторінок. */
export type AccessLevel = 'public' | 'auth' | 'chef' | 'moderator' | 'admin'
