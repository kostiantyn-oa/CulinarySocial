import type { ReactNode } from 'react'
import {
  closestCenter,
  DndContext,
  KeyboardSensor,
  PointerSensor,
  useSensor,
  useSensors,
} from '@dnd-kit/core'
import {
  rectSortingStrategy,
  SortableContext,
  sortableKeyboardCoordinates,
  verticalListSortingStrategy,
} from '@dnd-kit/sortable'
import { sortableAccessibility } from './accessibility'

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
      accessibility={sortableAccessibility}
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
