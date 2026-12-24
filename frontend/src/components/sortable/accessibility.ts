import type { Announcements, ScreenReaderInstructions } from '@dnd-kit/core'

// Підказки для екранних читачів українською (за замовчуванням dnd-kit говорить англійською)
const instructions: ScreenReaderInstructions = {
  draggable: 'Щоб перемістити, натисніть пробіл або Enter, далі стрілки. Пробіл — покласти, Escape — скасувати.',
}
const announcements: Announcements = {
  onDragStart: () => 'Елемент піднято.',
  onDragOver: ({ over }) => (over ? 'Нове місце обрано.' : 'Елемент поза списком.'),
  onDragEnd: ({ over }) => (over ? 'Елемент переміщено.' : 'Переміщення скасовано.'),
  onDragCancel: () => 'Переміщення скасовано.',
}

export const sortableAccessibility = { announcements, screenReaderInstructions: instructions }
