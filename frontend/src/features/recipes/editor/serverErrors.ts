import type { SentShape } from './formModel'

export interface MappedErrors {
  /** Шлях поля форми → повідомлення */
  fields: [string, string][]
  /** Помилки, які не прив'язані до конкретного поля */
  general: string[]
}

const SIMPLE_FIELDS = new Set([
  'title', 'description', 'servings', 'prepMinutes', 'cookMinutes', 'videoUrl',
  'cuisineId', 'categoryId', 'difficulty', 'tagIds', 'tipsHtml', 'storyHtml',
])

const ROW_FIELDS: Record<string, string> = { ingredientId: 'ingredient', amount: 'amount', unitId: 'unitId', note: 'note' }
const STEP_FIELDS: Record<string, string> = { text: 'text', timerSeconds: 'timerMinutes' }

/**
 * Ключі помилок бекенда («recipe.ingredientGroups[0].ingredients[1].unitId») → шляхи полів форми.
 * Індекси перераховуються: порожні рядки не надсилались, тож індекс у запиті ≠ індекс у формі.
 */
export function mapServerErrors(errors: Record<string, string[]>, sent: SentShape): MappedErrors {
  const result: MappedErrors = { fields: [], general: [] }

  for (const [rawKey, messages] of Object.entries(errors)) {
    const message = messages[0]
    if (!message) continue
    const key = rawKey.replace(/^recipe\.?/, '')

    const row = /^ingredientGroups\[(\d+)\]\.ingredients\[(\d+)\]\.(\w+)$/.exec(key)
    if (row) {
      const group = sent.groups[Number(row[1])]
      const item = group?.rows[Number(row[2])]
      const field = ROW_FIELDS[row[3] ?? '']
      if (group && item && field) {
        result.fields.push([`groups.${group.formIndex}.ingredients.${item.formIndex}.${field}`, message])
        continue
      }
    }

    const groupTitle = /^ingredientGroups\[(\d+)\]\.title$/.exec(key)
    if (groupTitle) {
      const group = sent.groups[Number(groupTitle[1])]
      if (group) {
        result.fields.push([`groups.${group.formIndex}.title`, message])
        continue
      }
    }

    const step = /^steps\[(\d+)\]\.(\w+)$/.exec(key)
    if (step) {
      const sentStep = sent.steps[Number(step[1])]
      const field = STEP_FIELDS[step[2] ?? '']
      if (sentStep && field) {
        result.fields.push([`steps.${sentStep.formIndex}.${field}`, message])
        continue
      }
    }

    if (SIMPLE_FIELDS.has(key)) {
      result.fields.push([key, message])
      continue
    }

    result.general.push(message)
  }

  return result
}
