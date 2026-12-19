export type Role = 'User' | 'Chef' | 'Moderator' | 'Admin'

/** Рівні доступу до сторінок з карти сторінок. */
export type AccessLevel = 'public' | 'auth' | 'chef' | 'moderator' | 'admin'

export interface CurrentUser {
  id: string
  userName: string
  displayName: string
  avatarUrl?: string
  roles: Role[]
}

export const ACCESS_LABELS: Record<AccessLevel, string> = {
  public: 'усі',
  auth: 'авторизовані',
  chef: 'кухарі',
  moderator: 'модератор',
  admin: 'адміністратор',
}
