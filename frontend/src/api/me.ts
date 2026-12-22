import { api } from './client'
import type { Diet, DietProfileDto, MyProfileDto, SettingsDto, UpdateProfileRequest, UserResponse } from './types'

/** /api/me — мій акаунт (усе — лише для авторизованих). */
export const meApi = {
  profile: () => api.get<MyProfileDto>('/me/profile').then((r) => r.data),
  updateProfile: (body: UpdateProfileRequest) => api.put<MyProfileDto>('/me/profile', body).then((r) => r.data),
  dietProfile: () => api.get<DietProfileDto>('/me/diet-profile').then((r) => r.data),
  updateDietProfile: (body: { allergenIds: string[]; diets: Diet[]; dislikedIngredientIds: string[] }) =>
    api.put<DietProfileDto>('/me/diet-profile', body).then((r) => r.data),
  settings: () => api.get<SettingsDto>('/me/settings').then((r) => r.data),
  updateSettings: (body: Pick<SettingsDto, 'themeMode' | 'accentColor'>) =>
    api.put<SettingsDto>('/me/settings', body).then((r) => r.data),
  changePassword: (body: { currentPassword: string | null; newPassword: string }) =>
    api.put('/me/password', body).then(() => undefined),
  changeEmail: (body: { newEmail: string; currentPassword: string | null }) =>
    api.put<UserResponse>('/me/email', body).then((r) => r.data),
  linkGoogle: (idToken: string) => api.post<UserResponse>('/me/google-link', { idToken }).then((r) => r.data),
  unlinkGoogle: () => api.delete<UserResponse>('/me/google-link').then((r) => r.data),
  deleteAccount: (body: { confirmUserName: string; password: string | null }) =>
    api.delete('/me', { data: body }).then(() => undefined),
}
