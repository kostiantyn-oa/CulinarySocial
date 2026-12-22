import { api } from './client'
import type { AuthResponse, UserResponse } from './types'

export interface LoginRequest {
  email: string
  password: string
  /** Згода відновити видалений акаунт (протягом 30 днів) */
  restoreAccount?: boolean
}

export interface RegisterRequest {
  email: string
  password: string
  userName: string
  displayName: string
}

/** Виклики /api/auth/*. Refresh token бекенд ставить/видаляє в cookie сам. */
export const authApi = {
  login: (body: LoginRequest) => api.post<AuthResponse>('/auth/login', body).then((r) => r.data),
  register: (body: RegisterRequest) => api.post<AuthResponse>('/auth/register', body).then((r) => r.data),
  google: (idToken: string, restoreAccount = false) =>
    api.post<AuthResponse>('/auth/google', { idToken, restoreAccount }).then((r) => r.data),
  logout: () => api.post('/auth/logout').then(() => undefined),
  me: () => api.get<UserResponse>('/auth/me').then((r) => r.data),
  confirmEmail: (token: string) => api.post('/auth/confirm-email', { token }).then(() => undefined),
  resendConfirmation: () => api.post('/auth/resend-confirmation').then(() => undefined),
  forgotPassword: (email: string) => api.post('/auth/forgot-password', { email }).then(() => undefined),
  resetPassword: (token: string, newPassword: string) =>
    api.post('/auth/reset-password', { token, newPassword }).then(() => undefined),
}
