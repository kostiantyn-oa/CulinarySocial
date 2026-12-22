import { createContext } from 'react'
import type { AuthResponse } from '../../api/types'
import type { LoginRequest, RegisterRequest } from '../../api/auth'
import type { CurrentUser } from './types'

/** loading — під час першого завантаження відновлюємо сесію з cookie. */
export type AuthStatus = 'loading' | 'authenticated' | 'guest'

export interface AuthContextValue {
  status: AuthStatus
  user: CurrentUser | null
  login: (body: LoginRequest) => Promise<AuthResponse>
  register: (body: RegisterRequest) => Promise<AuthResponse>
  googleSignIn: (idToken: string, restoreAccount?: boolean) => Promise<AuthResponse>
  logout: () => Promise<void>
  /** Перечитати користувача з сервера (наприклад, після підтвердження email). */
  reloadUser: () => Promise<void>
  /** Підставити користувача з відповіді (зміна email, Google) без зайвого запиту */
  setUser: (user: CurrentUser) => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
