import type { MediaRef, MenuLayout, MenuSetEditorDto, RecipeCardDto, SaveMenuRequest } from '../../../api/types'

export const MAX_SECTIONS = 14
export const MAX_ITEMS = 60

/** key — стабільний ключ рядка в браузері (для React і перетягування), на сервер не йде */
export interface EditorItem {
  key: string
  recipeId: string
  recipe: RecipeCardDto | null
}

export interface EditorSection {
  key: string
  title: string
  items: EditorItem[]
}

export interface MenuFormValues {
  title: string
  description: string
  cover: MediaRef | null
  layout: MenuLayout
  sections: EditorSection[]
  tagIds: string[]
}

let counter = 0
const newKey = (prefix: string) => `${prefix}-${++counter}`

export const newSection = (title = ''): EditorSection => ({ key: newKey('section'), title, items: [] })
export const newItem = (recipe: RecipeCardDto): EditorItem => ({ key: newKey('item'), recipeId: recipe.id, recipe })

export const toFormValues = (dto: MenuSetEditorDto | null): MenuFormValues => ({
  title: dto?.title ?? '',
  description: dto?.description ?? '',
  cover: dto?.cover ?? null,
  layout: dto?.layout ?? 'Sections',
  tagIds: dto?.tagIds ?? [],
  sections: (dto?.sections ?? []).map((s) => ({
    key: newKey('section'),
    title: s.title ?? '',
    items: s.items.map((i) => ({ key: newKey('item'), recipeId: i.recipeId, recipe: i.recipe })),
  })),
})

export const toRequest = (values: MenuFormValues): SaveMenuRequest => ({
  title: values.title,
  description: values.description.trim() || null,
  coverId: values.cover?.id ?? null,
  layout: values.layout,
  tagIds: values.tagIds,
  sections: values.sections.map((s) => ({ title: s.title.trim() || null, recipeIds: s.items.map((i) => i.recipeId) })),
})

export const countItems = (sections: EditorSection[]) => sections.reduce((sum, s) => sum + s.items.length, 0)

const findSection = (sections: EditorSection[], id: string) =>
  sections.findIndex((s) => s.key === id || s.items.some((i) => i.key === id))

/** Чи є такий рецепт у секції, куди тягнуть страву (двічі в одній секції — не можна). */
export function isDuplicateMove(sections: EditorSection[], activeKey: string, overKey: string): boolean {
  const from = sections[findSection(sections, activeKey)]
  const to = sections[findSection(sections, overKey)]
  const item = from?.items.find((i) => i.key === activeKey)
  return Boolean(item && to && from !== to && to.items.some((i) => i.recipeId === item.recipeId))
}

/** Переносить страву на місце overKey: іншої страви або самої секції (тоді — в кінець). */
export function moveItem(sections: EditorSection[], activeKey: string, overKey: string): EditorSection[] {
  const fromIndex = findSection(sections, activeKey)
  const toIndex = findSection(sections, overKey)
  const from = sections[fromIndex]
  const to = sections[toIndex]
  const item = from?.items.find((i) => i.key === activeKey)
  if (!from || !to || !item || activeKey === overKey || isDuplicateMove(sections, activeKey, overKey)) return sections

  if (from === to) {
    const target = to.items.findIndex((i) => i.key === overKey)
    if (target < 0) return sections // над самою секцією — місце не міняємо
    const items = to.items.filter((i) => i !== item)
    items.splice(target, 0, item)
    return sections.map((s) => (s === to ? { ...s, items } : s))
  }

  const over = to.items.findIndex((i) => i.key === overKey)
  const items = [...to.items]
  items.splice(over < 0 ? items.length : over, 0, item)
  return sections.map((s) => (s === from ? { ...s, items: s.items.filter((i) => i !== item) } : s === to ? { ...s, items } : s))
}

export function moveSection(sections: EditorSection[], activeKey: string, overKey: string): EditorSection[] {
  const from = sections.findIndex((s) => s.key === activeKey)
  const to = findSection(sections, overKey)
  const section = sections[from]
  if (!section || to < 0 || from === to) return sections
  const next = sections.filter((s) => s !== section)
  next.splice(to, 0, section)
  return next
}
