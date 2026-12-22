import type { AdaptationDetailDto, AdaptationRequest, ReplacementDto, ReplacementInput } from '../../api/types'

export const VERSION_TITLE_MAX = 100
export const VERSION_NOTES_MAX = 2000

export interface DraftReplacement extends ReplacementInput {
  /** Для показу в діалозі: «Молоко → Вівсяне молоко» */
  from: string
  to: string
}

/** Результат помічника, який можна зберегти як «Мою версію». */
export interface VersionDraft {
  title: string
  /** На скільки порцій вказано кількості замін */
  baseServings: number
  /** null — помічник порцій не змінював */
  servings: number | null
  notes: string | null
  replacements: DraftReplacement[]
}

/** null — продукту немає в довіднику: його алергени невідомі, тож зберегти не можна (рішення етапу 7) */
export function toDraftReplacement(recipeIngredientId: string, from: string, r: ReplacementDto): DraftReplacement | null {
  if (r.ingredientId === null) return null
  return { recipeIngredientId, ingredientId: r.ingredientId, amount: r.amount, unitId: r.unit?.id ?? null, comment: r.effect, from, to: r.name }
}

const toInput = ({ recipeIngredientId, ingredientId, amount, unitId, comment }: ReplacementInput): ReplacementInput => ({
  recipeIngredientId,
  ingredientId,
  amount,
  unitId,
  comment,
})

/** Збережені заміни у форматі запиту. Заміни без оригіналу бекенд зберігає сам, тож їх тут немає. */
export const savedInputs = (version: AdaptationDetailDto): ReplacementInput[] =>
  version.replacements.flatMap((r) =>
    r.recipeIngredientId === null
      ? []
      : [{ recipeIngredientId: r.recipeIngredientId, ingredientId: r.ingredientId, amount: r.amount, unitId: r.unit?.id ?? null, comment: r.comment }],
  )

const joinNotes = (a: string | null, b: string | null) => [a, b].filter(Boolean).join('\n\n').slice(0, VERSION_NOTES_MAX) || null

export const newVersionRequest = (draft: VersionDraft, fields: { title: string; servings: number; notes: string }): AdaptationRequest => ({
  title: fields.title.trim(),
  servings: fields.servings,
  notes: fields.notes.trim() || null,
  replacements: draft.replacements.map(toInput),
})

/** Додає чернетку до наявної версії: нова заміна того самого інгредієнта витісняє стару. */
export function mergeIntoVersion(version: AdaptationDetailDto, draft: VersionDraft): AdaptationRequest {
  const replaced = new Set(draft.replacements.map((r) => r.recipeIngredientId))
  // кількості у версії — на її baseServings, а в чернетці — на порції рецепта зараз
  const factor = version.baseServings / draft.baseServings
  return {
    title: version.title,
    servings: draft.servings ?? version.servings,
    notes: joinNotes(version.notes, draft.notes),
    replacements: [
      ...savedInputs(version).filter((r) => !replaced.has(r.recipeIngredientId)),
      ...draft.replacements.map((r) => ({ ...toInput(r), amount: r.amount === null ? null : Math.round(r.amount * factor * 1000) / 1000 })),
    ],
  }
}
