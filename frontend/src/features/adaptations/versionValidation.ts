import { VERSION_NOTES_MAX, VERSION_TITLE_MAX } from './versionDraft'

export interface VersionFieldValues {
  title: string
  servings: string
  notes: string
}

export type VersionFieldErrors = Partial<Record<keyof VersionFieldValues, string>>

/** Ті самі межі, що й на бекенді (AdaptationConstraints) */
export function validateVersion({ title, servings, notes }: VersionFieldValues): VersionFieldErrors {
  const errors: VersionFieldErrors = {}
  if (!title.trim()) errors.title = 'Вкажіть назву версії.'
  else if (title.trim().length > VERSION_TITLE_MAX) errors.title = `Не більше ${VERSION_TITLE_MAX} символів.`
  const count = Number(servings)
  if (!Number.isInteger(count) || count < 1 || count > 100) errors.servings = 'Від 1 до 100 порцій.'
  if (notes.trim().length > VERSION_NOTES_MAX) errors.notes = `Не більше ${VERSION_NOTES_MAX} символів.`
  return errors
}
