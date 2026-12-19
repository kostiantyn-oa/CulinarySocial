/** Client ID з .env.local. Порожній або заглушка — кнопку Google не показуємо. */
const clientId = import.meta.env.VITE_GOOGLE_CLIENT_ID?.trim() ?? ''

export const googleClientId = clientId.endsWith('.apps.googleusercontent.com') && !clientId.startsWith('ВАШ')
  ? clientId
  : null
