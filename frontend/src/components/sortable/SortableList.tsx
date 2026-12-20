import type { ReactNode } from 'react'
import {
  closestCenter,
  DndContext,
  KeyboardSensor,
  PointerSensor,
  useSensor,
  useSensors,
  type Announcements,
  type ScreenReaderInstructions,
} from '@dnd-kit/core'
import {
  rectSortingStrategy,
  SortableContext,
  sortableKeyboardCoordinates,
  verticalListSortingStrategy,
} from '@dnd-kit/sortable'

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

interface SortableListProps {
  /** Стабільні id елементів (fieldId з useFieldArray) у поточному порядку */
  ids: string[]
  onMove: (from: number, to: number) => void
  /** grid — для сітки фото, інакше вертикальний список */
  layout?: 'list' | 'grid'
  children: ReactNode
}

/**
 * Перетягування (dnd-kit): мишею — після зсуву на 5 px (щоб клік по полю не починав перетягування),
 * з клавіатури — пробіл і стрілки на ручці.
 */
export function SortableList({ ids, onMove, layout = 'list', children }: SortableListProps) {
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  )

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={closestCenter}
      accessibility={{ announcements, screenReaderInstructions: instructions }}
      onDragEnd={({ active, over }) => {
        if (!over || active.id === over.id) return
        const from = ids.indexOf(String(active.id))
        const to = ids.indexOf(String(over.id))
        if (from >= 0 && to >= 0) onMove(from, to)
      }}
    >
      <SortableContext items={ids} strategy={layout === 'grid' ? rectSortingStrategy : verticalListSortingStrategy}>
        {children}
      </SortableContext>
    </DndContext>
  )
}
