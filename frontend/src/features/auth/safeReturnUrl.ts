/**
 * Куди повернутися після входу. Лише внутрішні шляхи: «/studio» — так,
 * «//evil.com» чи «https://evil.com» — ні (захист від open redirect).
 */
export function safeReturnUrl(value: string | null, fallback = '/'): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return fallback
  }
  if (value.startsWith('/login') || value.startsWith('/register')) {
    return fallback
  }
  return value
}
