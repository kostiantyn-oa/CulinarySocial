import type { Difficulty, IngredientDto, MediaRef, RecipeEditorDto, SaveRecipeRequest } from '../../../api/types'

/**
 * Модель форми редактора. Числа зберігаються рядками (порожнє поле ≠ 0),
 * а кожен рядок має стабільний key: за ним після збереження зіставляються id від сервера.
 */
export interface IngredientRowValues {
  key: string
  ingredient: IngredientDto | null
  amount: string
  unitId: string
  note: string
  isOptional: boolean
  isMain: boolean
}

export interface GroupValues {
  key: string
  title: string
  ingredients: IngredientRowValues[]
}

export interface StepValues {
  key: string
  text: string
  image: MediaRef | null
  timerMinutes: string
}

export interface RecipeFormValues {
  title: string
  description: string
  cover: MediaRef | null
  cuisineId: string
  categoryId: string
  difficulty: Difficulty
  prepMinutes: string
  cookMinutes: string
  servings: string
  videoUrl: string
  tipsHtml: string
  storyHtml: string
  gallery: MediaRef[]
  tagIds: string[]
  groups: GroupValues[]
  steps: StepValues[]
}

const newKey = () => crypto.randomUUID()

export const emptyRow = (): IngredientRowValues => ({
  key: newKey(),
  ingredient: null,
  amount: '',
  unitId: '',
  note: '',
  isOptional: false,
  isMain: false,
})

export const emptyGroup = (rows = 1): GroupValues => ({
  key: newKey(),
  title: '',
  ingredients: Array.from({ length: rows }, emptyRow),
})

export const emptyStep = (): StepValues => ({ key: newKey(), text: '', image: null, timerMinutes: '' })

export const emptyRecipe = (): RecipeFormValues => ({
  title: '',
  description: '',
  cover: null,
  cuisineId: '',
  categoryId: '',
  difficulty: 'Easy',
  prepMinutes: '',
  cookMinutes: '',
  servings: '4',
  videoUrl: '',
  tipsHtml: '',
  storyHtml: '',
  gallery: [],
  tagIds: [],
  groups: [emptyGroup(3)],
  steps: [emptyStep(), emptyStep()],
})

/** Ключі рядків, що вже є на сервері, — key → id. Для даних із сервера key = id. */
export type ServerIds = Map<string, string>

const str = (value: number | string | null | undefined) => (value === null || value === undefined ? '' : String(value))

export function fromDto(dto: RecipeEditorDto, ids: ServerIds): RecipeFormValues {
  const remember = (id: string) => {
    ids.set(id, id)
    return id
  }

  return {
    title: dto.title,
    description: dto.description ?? '',
    cover: dto.cover,
    cuisineId: dto.cuisineId ?? '',
    categoryId: dto.categoryId ?? '',
    difficulty: dto.difficulty,
    prepMinutes: str(dto.prepMinutes),
    cookMinutes: str(dto.cookMinutes),
    servings: str(dto.servings),
    videoUrl: dto.videoUrl ?? '',
    tipsHtml: dto.tipsHtml ?? '',
    storyHtml: dto.storyHtml ?? '',
    gallery: dto.gallery,
    tagIds: dto.tagIds,
    groups:
      dto.ingredientGroups.length > 0
        ? dto.ingredientGroups.map((g) => ({
            key: remember(g.id),
            title: g.title ?? '',
            ingredients: g.ingredients.map((i) => ({
              key: remember(i.id),
              ingredient: i.ingredient,
              amount: str(i.amount),
              unitId: i.unitId ?? '',
              note: i.note ?? '',
              isOptional: i.isOptional,
              isMain: i.isMain,
            })),
          }))
        : [emptyGroup(3)],
    steps:
      dto.steps.length > 0
        ? dto.steps.map((s) => ({
            key: remember(s.id),
            text: s.text,
            image: s.image,
            timerMinutes: s.timerSeconds === null ? '' : String(Math.round((s.timerSeconds / 60) * 100) / 100),
          }))
        : [emptyStep()],
  }
}

/** Що саме пішло на сервер: потрібно, щоб зіставити id і помилки з рядками форми. */
export interface SentShape {
  groups: { key: string; formIndex: number; rows: { key: string; formIndex: number }[] }[]
  steps: { key: string; formIndex: number }[]
}

const parseNumber = (value: string): number | null => {
  const normalized = value.trim().replace(',', '.')
  if (normalized === '') return null
  const number = Number(normalized)
  return Number.isFinite(number) ? number : null
}

const parseInteger = (value: string): number | null => {
  const number = parseNumber(value)
  return number === null ? null : Math.round(number)
}

const text = (value: string) => (value.trim() === '' ? null : value.trim())

/**
 * Форма → тіло запиту. Порожні рядки (без інгредієнта) і порожні кроки не надсилаються:
 * автозбереження не має падати через рядок, який користувач ще не заповнив.
 */
export function toRequest(values: RecipeFormValues, ids: ServerIds): { body: SaveRecipeRequest; sent: SentShape } {
  const sent: SentShape = { groups: [], steps: [] }

  const ingredientGroups: SaveRecipeRequest['ingredientGroups'] = []
  values.groups.forEach((group, groupIndex) => {
    const rows = group.ingredients
      .map((row, rowIndex) => ({ row, rowIndex }))
      .filter(({ row }) => row.ingredient !== null)
    if (rows.length === 0 && group.title.trim() === '') return

    sent.groups.push({ key: group.key, formIndex: groupIndex, rows: rows.map(({ row, rowIndex }) => ({ key: row.key, formIndex: rowIndex })) })
    ingredientGroups.push({
      id: ids.get(group.key) ?? null,
      title: text(group.title),
      ingredients: rows.map(({ row }) => ({
        id: ids.get(row.key) ?? null,
        ingredientId: row.ingredient!.id,
        amount: parseNumber(row.amount),
        unitId: row.unitId || null,
        note: text(row.note),
        isOptional: row.isOptional,
        isMain: row.isMain,
      })),
    })
  })

  const steps: SaveRecipeRequest['steps'] = []
  values.steps.forEach((step, stepIndex) => {
    if (step.text.trim() === '' && step.image === null) return
    sent.steps.push({ key: step.key, formIndex: stepIndex })
    const minutes = parseNumber(step.timerMinutes)
    steps.push({
      id: ids.get(step.key) ?? null,
      text: step.text.trim(),
      imageId: step.image?.id ?? null,
      timerSeconds: minutes === null ? null : Math.round(minutes * 60),
    })
  })

  return {
    body: {
      title: values.title.trim(),
      description: text(values.description),
      coverId: values.cover?.id ?? null,
      cuisineId: values.cuisineId || null,
      categoryId: values.categoryId || null,
      difficulty: values.difficulty,
      prepMinutes: parseInteger(values.prepMinutes),
      cookMinutes: parseInteger(values.cookMinutes),
      servings: parseInteger(values.servings) ?? 0,
      videoUrl: text(values.videoUrl),
      tipsHtml: text(values.tipsHtml),
      storyHtml: text(values.storyHtml),
      galleryIds: values.gallery.map((m) => m.id),
      tagIds: values.tagIds,
      ingredientGroups,
      steps,
    },
    sent,
  }
}

/** Після збереження: нові рядки отримують id від сервера (порядок у відповіді — як у запиті). */
export function rememberServerIds(dto: RecipeEditorDto, sent: SentShape, ids: ServerIds) {
  sent.groups.forEach((group, i) => {
    const serverGroup = dto.ingredientGroups[i]
    if (!serverGroup) return
    ids.set(group.key, serverGroup.id)
    group.rows.forEach((row, j) => {
      const serverRow = serverGroup.ingredients[j]
      if (serverRow) ids.set(row.key, serverRow.id)
    })
  })
  sent.steps.forEach((step, i) => {
    const serverStep = dto.steps[i]
    if (serverStep) ids.set(step.key, serverStep.id)
  })
}
