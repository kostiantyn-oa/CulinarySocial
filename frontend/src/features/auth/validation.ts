/**
 * Ті самі правила, що й на бекенді (ValidationRules.cs, UserNameRules.cs) — щоб користувач бачив
 * помилку одразу. Остаточна перевірка все одно на сервері.
 */
export const PASSWORD_MIN = 8
export const PASSWORD_MAX = 128
export const USERNAME_MIN = 3
export const USERNAME_MAX = 30
export const DISPLAY_NAME_MAX = 100

const USERNAME_REGEX = /^[a-z0-9](?:[a-z0-9_]|\.(?!\.))*[a-z0-9]$/

export const normalizeUserName = (value: string) => value.trim().replace(/^@+/, '').toLowerCase()

export function validatePassword(value: string): true | string {
  if (!value) return 'Вкажіть пароль.'
  if (value.length < PASSWORD_MIN) return `Пароль має містити щонайменше ${PASSWORD_MIN} символів.`
  if (value.length > PASSWORD_MAX) return `Пароль має містити не більше ${PASSWORD_MAX} символів.`
  if (!/\p{L}/u.test(value)) return 'Пароль має містити хоча б одну літеру.'
  if (!/\p{Nd}/u.test(value)) return 'Пароль має містити хоча б одну цифру.'
  return true
}

export function validateUserName(value: string): true | string {
  const userName = normalizeUserName(value)
  if (!userName) return 'Вкажіть @username.'
  if (userName.length < USERNAME_MIN || userName.length > USERNAME_MAX || !USERNAME_REGEX.test(userName)) {
    return `${USERNAME_MIN}–${USERNAME_MAX} символів: латинські літери, цифри, «_» і «.»; на початку й у кінці — літера або цифра.`
  }
  return true
}

export function validateEmail(value: string): true | string {
  if (!value.trim()) return 'Вкажіть email.'
  if (!/^[^\s@]+@[^\s@]+$/.test(value.trim())) return 'Невірний формат email.'
  return true
}
