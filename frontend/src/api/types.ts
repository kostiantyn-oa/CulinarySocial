/** Типи відповідей бекенда (JSON у camelCase, enum-и рядками). */

export type Role = 'User' | 'Chef' | 'Moderator' | 'Admin'

export interface UserResponse {
  id: string
  email: string
  userName: string
  displayName: string
  avatarId: string | null
  emailConfirmed: boolean
  hasPassword: boolean
  isGoogleLinked: boolean
  roles: Role[]
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  user: UserResponse
  /** true — акаунт щойно створено через Google */
  isNewUser: boolean
}
