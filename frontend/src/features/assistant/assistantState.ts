import type { AdaptationDiet } from '../../api/types'

export type AssistantTab = 'substitute' | 'diet' | 'servings' | 'ask'

/** З чим відкрито панель: вкладка й заздалегідь вибране (інгредієнт, дієта, порції). */
export interface AssistantTarget {
  tab: AssistantTab
  itemId?: string
  diet?: AdaptationDiet
  servings?: number
}

export type OpenAssistant = (target: AssistantTarget) => void
