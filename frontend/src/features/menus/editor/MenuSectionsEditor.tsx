import { useRef, useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import IconButton from '@mui/material/IconButton'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import {
  closestCenter,
  DndContext,
  DragOverlay,
  KeyboardSensor,
  pointerWithin,
  PointerSensor,
  useSensor,
  useSensors,
  type CollisionDetection,
  type UniqueIdentifier,
} from '@dnd-kit/core'
import { SortableContext, sortableKeyboardCoordinates, verticalListSortingStrategy } from '@dnd-kit/sortable'
import type { MenuLayout } from '../../../api/types'
import { useNotify } from '../../../components/notify/useNotify'
import { sortableAccessibility } from '../../../components/sortable/accessibility'
import { DragHandle } from '../../../components/sortable/DragHandle'
import { useSortableItem } from '../../../components/sortable/useSortableItem'
import { RecipePickerDialog } from '../../blog/editor/RecipePickerDialog'
import { formatMinutes } from '../../recipes/labels'
import { sectionTitle } from '../menuLabels'
import {
  countItems,
  isDuplicateMove,
  MAX_ITEMS,
  MAX_SECTIONS,
  moveItem,
  moveSection,
  newItem,
  newSection,
  type EditorItem,
  type EditorSection,
} from './menuForm'

const SECTION_PRESETS = ['Закуска', 'Основна страва', 'Десерт', 'Напій']
const WEEK = ['Понеділок', 'Вівторок', 'Середа', 'Четвер', "П'ятниця", 'Субота', 'Неділя']

const isSectionId = (id: UniqueIdentifier) => String(id).startsWith('section-')

/** Секція стає на місце секції; страва — на місце страви під курсором, а в порожній секції — в саму секцію. */
const collisionDetection: CollisionDetection = (args) => {
  if (isSectionId(args.active.id)) {
    return closestCenter({ ...args, droppableContainers: args.droppableContainers.filter((c) => isSectionId(c.id)) })
  }
  const hits = pointerWithin(args)
  const items = hits.filter((h) => !isSectionId(h.id))
  if (items.length > 0) return items
  return hits.length > 0 ? hits : closestCenter(args) // closestCenter — для клавіатури й за межами списку
}

interface MenuSectionsEditorProps {
  layout: MenuLayout
  value: EditorSection[]
  onChange: (sections: EditorSection[]) => void
}

/** Секції (дні) сету: назви, рецепти через пошук, перетягування всередині й між секціями. */
export function MenuSectionsEditor({ layout, value, onChange }: MenuSectionsEditorProps) {
  const notify = useNotify()
  const [picking, setPicking] = useState<string | null>(null)
  const [dragged, setDragged] = useState<EditorItem | EditorSection | null>(null)
  const beforeDrag = useRef(value)
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  )

  const days = layout === 'Days'
  const full = countItems(value) >= MAX_ITEMS
  const pickingSection = value.find((s) => s.key === picking)
  const update = (key: string, change: (section: EditorSection) => EditorSection) => onChange(value.map((s) => (s.key === key ? change(s) : s)))
  const add = (...titles: string[]) => onChange([...value, ...titles.map((t) => newSection(t))].slice(0, MAX_SECTIONS))
  const unusedPresets = SECTION_PRESETS.filter((p) => !value.some((s) => s.title.trim().toLowerCase() === p.toLowerCase()))

  return (
    <Stack spacing={2}>
      <DndContext
        sensors={sensors}
        collisionDetection={collisionDetection}
        accessibility={sortableAccessibility}
        onDragStart={({ active }) => {
          beforeDrag.current = value
          setDragged(value.find((s) => s.key === active.id) ?? value.flatMap((s) => s.items).find((i) => i.key === active.id) ?? null)
        }}
        onDragOver={({ active, over }) => {
          // між секціями переносимо одразу — видно, куди страва стане
          if (!over || isSectionId(active.id)) return
          const from = value.find((s) => s.items.some((i) => i.key === active.id))
          const to = value.find((s) => s.key === over.id || s.items.some((i) => i.key === over.id))
          if (from !== to) onChange(moveItem(value, String(active.id), String(over.id)))
        }}
        onDragEnd={({ active, over }) => {
          setDragged(null)
          if (!over) return
          const [activeKey, overKey] = [String(active.id), String(over.id)]
          if (isSectionId(active.id)) onChange(moveSection(value, activeKey, overKey))
          else if (isDuplicateMove(value, activeKey, overKey)) notify(days ? 'Цей рецепт уже є в цьому дні.' : 'Цей рецепт уже є в цій секції.', { severity: 'info' })
          else onChange(moveItem(value, activeKey, overKey))
        }}
        onDragCancel={() => {
          setDragged(null)
          onChange(beforeDrag.current)
        }}
      >
        <SortableContext items={value.map((s) => s.key)} strategy={verticalListSortingStrategy}>
          {value.map((section, index) => (
            <SectionCard
              key={section.key}
              section={section}
              name={sectionTitle(layout, section.title, index)}
              days={days}
              canAdd={!full}
              onTitle={(title) => update(section.key, (s) => ({ ...s, title }))}
              onAdd={() => setPicking(section.key)}
              onRemove={() => onChange(value.filter((s) => s.key !== section.key))}
              onRemoveItem={(key) => update(section.key, (s) => ({ ...s, items: s.items.filter((i) => i.key !== key) }))}
            />
          ))}
        </SortableContext>
        <DragOverlay>
          {dragged && (
            <Paper elevation={6} sx={{ p: 1.5 }}>
              <Typography sx={{ fontWeight: 600 }} noWrap>
                {'items' in dragged ? sectionTitle(layout, dragged.title, value.findIndex((s) => s.key === dragged.key)) : (dragged.recipe?.title ?? 'Недоступний рецепт')}
              </Typography>
            </Paper>
          )}
        </DragOverlay>
      </DndContext>

      {value.length < MAX_SECTIONS && (
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
          <Button variant="outlined" startIcon={<AddOutlined />} onClick={() => add('')}>
            {days ? 'Додати день' : 'Додати секцію'}
          </Button>
          {days
            ? value.length === 0 && <Chip label="Цілий тиждень" variant="outlined" onClick={() => add(...WEEK)} />
            : unusedPresets.map((preset) => <Chip key={preset} label={preset} variant="outlined" onClick={() => add(preset)} />)}
        </Stack>
      )}

      {pickingSection && (
        <RecipePickerDialog
          title={`Додати страву: ${sectionTitle(layout, pickingSection.title, value.indexOf(pickingSection))}`}
          pickedIds={pickingSection.items.map((i) => i.recipeId)}
          onClose={() => setPicking(null)}
          onPick={(recipe) => {
            if (full) notify(`У сеті — не більше ${MAX_ITEMS} рецептів.`, { severity: 'info' })
            else update(pickingSection.key, (s) => ({ ...s, items: [...s.items, newItem(recipe)] }))
          }}
        />
      )}
    </Stack>
  )
}

interface SectionCardProps {
  section: EditorSection
  name: string
  days: boolean
  canAdd: boolean
  onTitle: (title: string) => void
  onAdd: () => void
  onRemove: () => void
  onRemoveItem: (key: string) => void
}

function SectionCard({ section, name, days, canAdd, onTitle, onAdd, onRemove, onRemoveItem }: SectionCardProps) {
  const { setNodeRef, style, handleProps } = useSortableItem(section.key)
  return (
    <Paper ref={setNodeRef} style={style} variant="outlined" sx={{ p: 2 }}>
      <Stack spacing={1.5}>
        <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
          <DragHandle {...handleProps} label={`Перемістити: ${name}`} />
          <TextField
            size="small"
            fullWidth
            label={days ? 'День' : 'Секція'}
            placeholder={days ? name : 'Назва секції'}
            value={section.title}
            onChange={(e) => onTitle(e.target.value)}
            slotProps={{ htmlInput: { maxLength: 100 }, inputLabel: { shrink: true } }}
          />
          <IconButton onClick={onRemove} aria-label={`Видалити: ${name}`}>
            <DeleteOutlined fontSize="small" />
          </IconButton>
        </Stack>

        <SortableContext items={section.items.map((i) => i.key)} strategy={verticalListSortingStrategy}>
          <Stack spacing={1}>
            {section.items.map((item) => (
              <DishRow key={item.key} item={item} onRemove={() => onRemoveItem(item.key)} />
            ))}
          </Stack>
        </SortableContext>
        {section.items.length === 0 && (
          <Typography variant="body2" color="textSecondary" sx={{ py: 1.5, textAlign: 'center', border: 1, borderStyle: 'dashed', borderColor: 'divider', borderRadius: 1 }}>
            {days ? 'Додайте рецепт або перетягніть сюди з іншого дня' : 'Додайте рецепт або перетягніть сюди з іншої секції'}
          </Typography>
        )}
        <Box>
          <Button size="small" startIcon={<AddOutlined />} onClick={onAdd} disabled={!canAdd}>
            Додати рецепт
          </Button>
        </Box>
      </Stack>
    </Paper>
  )
}

function DishRow({ item, onRemove }: { item: EditorItem; onRemove: () => void }) {
  const { setNodeRef, style, handleProps, isDragging } = useSortableItem(item.key)
  const { recipe } = item
  const title = recipe?.title ?? 'Рецепт недоступний'
  return (
    <Stack
      ref={setNodeRef}
      direction="row"
      spacing={1}
      sx={{ alignItems: 'center', p: 0.75, border: 1, borderColor: recipe ? 'divider' : 'warning.main', borderRadius: 1, bgcolor: 'background.paper' }}
      style={{ ...style, opacity: isDragging ? 0.35 : undefined }}
    >
      <DragHandle {...handleProps} label={`Перемістити страву: ${title}`} />
      <Avatar variant="rounded" src={recipe?.cover?.url} alt="">
        <RestaurantOutlined fontSize="small" />
      </Avatar>
      <Box sx={{ flexGrow: 1, minWidth: 0 }}>
        <Typography variant="body2" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
          {title}
        </Typography>
        <Typography variant="body2" color="textSecondary">
          {recipe
            ? [recipe.author.displayName, recipe.totalMinutes !== null && formatMinutes(recipe.totalMinutes)].filter(Boolean).join(' · ')
            : 'Видалений або прихований — читачі його не бачать'}
        </Typography>
      </Box>
      <IconButton size="small" onClick={onRemove} aria-label={`Прибрати: ${title}`}>
        <CloseOutlined fontSize="small" />
      </IconButton>
    </Stack>
  )
}
