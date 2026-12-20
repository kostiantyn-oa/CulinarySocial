/** Ті самі обмеження, що на бекенді (MediaConstraints); у браузері — лише для швидкої підказки. */
export const IMAGE_MAX_BYTES = 10 * 1024 * 1024
export const IMAGE_ACCEPT = ['image/jpeg', 'image/png', 'image/webp']

export function validateImage(file: File): string | null {
  if (!IMAGE_ACCEPT.includes(file.type)) return `«${file.name}»: оберіть зображення JPEG, PNG або WebP.`
  if (file.size > IMAGE_MAX_BYTES) return `«${file.name}»: файл більший за 10 МБ.`
  return null
}
