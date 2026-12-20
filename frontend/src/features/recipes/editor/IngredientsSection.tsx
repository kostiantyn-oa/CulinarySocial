import AddOutlined from '@mui/icons-material/AddOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import FormControlLabel from '@mui/material/FormControlLabel'
import IconButton from '@mui/material/IconButton'
import ListSubheader from '@mui/material/ListSubheader'
import MenuItem from '@mui/material/MenuItem'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Tooltip from '@mui/material/Tooltip'
import { Controller, useFieldArray, useFormContext } from 'react-hook-form'
import type { UnitDto, UnitGroup } from '../../../api/types'
import { muiField } from '../../../components/form/muiField'
import { DragHandle } from '../../../components/sortable/DragHandle'
import { SortableList } from '../../../components/sortable/SortableList'
import { useSortableItem } from '../../../components/sortable/useSortableItem'
import { IngredientAutocomplete } from '../../dictionaries/IngredientAutocomplete'
import { useUnits } from '../../dictionaries/useDictionaries'
import { emptyGroup, emptyRow, type RecipeFormValues } from './formModel'
import { decimalOnly } from './numberInput'
import { SectionCard } from './SectionCard'

const MAX_GROUPS = 10

const UNIT_GROUP_LABELS: Record<UnitGroup, string> = { Mass: 'Маса', Volume: 'Об\'єм', Piece: 'Штуки', Other: 'Інше' }

export function IngredientsSection({ generalError }: { generalError?: string | null }) {
  const { control } = useFormContext<RecipeFormValues>()
  const groups = useFieldArray({ control, name: 'groups', keyName: 'fieldId' })

  return (
    <SectionCard
      title="Інгредієнти"
      hint="Порожня кількість означає «за смаком». «Основний» — для пошуку за залишками в холодильнику. Мітки дієт і алергени розраховуються автоматично."
    >
      {generalError && <Alert severity="error">{generalError}</Alert>}

      <SortableList ids={groups.fields.map((g) => g.fieldId)} onMove={groups.move}>
        {groups.fields.map((group, groupIndex) => (
          <IngredientGroup
            key={group.fieldId}
            sortableId={group.fieldId}
            groupIndex={groupIndex}
            single={groups.fields.length === 1}
            onRemove={() => groups.remove(groupIndex)}
          />
        ))}
      </SortableList>

      <Box>
        <Button
          startIcon={<AddOutlined />}
          onClick={() => groups.append(emptyGroup(2))}
          disabled={groups.fields.length >= MAX_GROUPS}
        >
          Додати групу інгредієнтів
        </Button>
      </Box>
    </SectionCard>
  )
}

interface IngredientGroupProps {
  sortableId: string
  groupIndex: number
  single: boolean
  onRemove: () => void
}

function IngredientGroup({ sortableId, groupIndex, single, onRemove }: IngredientGroupProps) {
  const { setNodeRef, style, handleProps } = useSortableItem(sortableId)
  const {
    control,
    register,
    formState: { errors },
  } = useFormContext<RecipeFormValues>()
  const rows = useFieldArray({ control, name: `groups.${groupIndex}.ingredients`, keyName: 'fieldId' })

  return (
    <Paper ref={setNodeRef} style={style} variant="outlined" sx={{ p: 2 }}>
      <Stack spacing={2}>
        <Stack direction="row" spacing={1} sx={{ alignItems: 'flex-start' }}>
          {!single && (
            <Box sx={{ pt: 0.5 }}>
              <DragHandle {...handleProps} label={`Перемістити групу ${groupIndex + 1}`} />
            </Box>
          )}
          <TextField
            label={single ? 'Назва групи (необов\'язково)' : 'Назва групи'}
            placeholder="Для тіста"
            size="small"
            fullWidth
            {...muiField(register(`groups.${groupIndex}.title`), errors.groups?.[groupIndex]?.title)}
          />
          {!single && (
            <Tooltip title="Видалити групу">
              <IconButton onClick={onRemove} aria-label="Видалити групу">
                <DeleteOutlined />
              </IconButton>
            </Tooltip>
          )}
        </Stack>

        <SortableList ids={rows.fields.map((r) => r.fieldId)} onMove={rows.move}>
          {rows.fields.map((row, rowIndex) => (
            <IngredientRow
              key={row.fieldId}
              sortableId={row.fieldId}
              groupIndex={groupIndex}
              rowIndex={rowIndex}
              onRemove={() => (rows.fields.length > 1 ? rows.remove(rowIndex) : rows.update(rowIndex, emptyRow()))}
            />
          ))}
        </SortableList>

        <Box>
          <Button size="small" startIcon={<AddOutlined />} onClick={() => rows.append(emptyRow())}>
            Додати інгредієнт
          </Button>
        </Box>
      </Stack>
    </Paper>
  )
}

interface IngredientRowProps {
  sortableId: string
  groupIndex: number
  rowIndex: number
  onRemove: () => void
}

function IngredientRow({ sortableId, groupIndex, rowIndex, onRemove }: IngredientRowProps) {
  const { setNodeRef, style, handleProps } = useSortableItem(sortableId)
  const {
    control,
    register,
    formState: { errors },
  } = useFormContext<RecipeFormValues>()
  const { data: units = [] } = useUnits()
  const path = `groups.${groupIndex}.ingredients.${rowIndex}` as const
  const rowErrors = errors.groups?.[groupIndex]?.ingredients?.[rowIndex]

  return (
    <Box
      ref={setNodeRef}
      style={style}
      sx={{
        display: 'grid',
        columnGap: 1,
        rowGap: 1,
        alignItems: 'start',
        bgcolor: 'background.paper',
        // Два рядки: «що і скільки» та «примітка й позначки»; на телефоні — у стовпчик
        gridTemplateColumns: { xs: 'auto 1fr 1fr auto', md: 'auto minmax(0, 3fr) 100px 150px auto' },
        gridTemplateAreas: {
          xs: '"handle ing ing del" ". amount unit unit" ". note note note" ". flags flags flags"',
          md: '"handle ing amount unit del" ". note flags flags flags"',
        },
        pb: 2,
        borderBottom: 1,
        borderColor: 'divider',
      }}
    >
      <Box sx={{ gridArea: 'handle', pt: 1 }}>
        <DragHandle {...handleProps} label={`Перемістити інгредієнт ${rowIndex + 1}`} />
      </Box>

      <Box sx={{ gridArea: 'ing', minWidth: 0 }}>
        <Controller
          control={control}
          name={`${path}.ingredient`}
          render={({ field, fieldState }) => (
            <IngredientAutocomplete
              value={field.value}
              onChange={field.onChange}
              error={Boolean(fieldState.error)}
              helperText={fieldState.error?.message}
            />
          )}
        />
      </Box>

      <Controller
        control={control}
        name={`${path}.amount`}
        render={({ field, fieldState }) => (
          <TextField
            label="К-сть"
            placeholder="за смаком"
            sx={{ gridArea: 'amount' }}
            value={field.value}
            onChange={(e) => field.onChange(decimalOnly(e.target.value))}
            onBlur={field.onBlur}
            inputRef={field.ref}
            error={Boolean(fieldState.error)}
            helperText={fieldState.error?.message}
            slotProps={{ htmlInput: { inputMode: 'decimal', maxLength: 9 } }}
          />
        )}
      />

      <Controller
        control={control}
        name={`${path}.unitId`}
        render={({ field, fieldState }) => (
          <TextField
            select
            label="Одиниця"
            sx={{ gridArea: 'unit' }}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            inputRef={field.ref}
            error={Boolean(fieldState.error)}
            helperText={fieldState.error?.message}
          >
            <MenuItem value="">—</MenuItem>
            {unitOptions(units)}
          </TextField>
        )}
      />

      <Box sx={{ gridArea: 'del', pt: 1 }}>
        <Tooltip title="Видалити рядок">
          <IconButton onClick={onRemove} aria-label={`Видалити інгредієнт ${rowIndex + 1}`} size="small">
            <DeleteOutlined fontSize="small" />
          </IconButton>
        </Tooltip>
      </Box>

      <TextField
        label="Примітка"
        placeholder="дрібно нарізаний"
        size="small"
        sx={{ gridArea: 'note' }}
        {...muiField(register(`${path}.note`), rowErrors?.note)}
        slotProps={{ htmlInput: { maxLength: 200 } }}
      />

      <Stack direction="row" sx={{ gridArea: 'flags', alignItems: 'center', flexWrap: 'wrap', columnGap: 1 }}>
        <Controller
          control={control}
          name={`${path}.isMain`}
          render={({ field }) => (
            <FormControlLabel
              control={<Checkbox size="small" checked={field.value} onChange={(e) => field.onChange(e.target.checked)} />}
              label="Основний"
            />
          )}
        />
        <Controller
          control={control}
          name={`${path}.isOptional`}
          render={({ field }) => (
            <FormControlLabel
              control={<Checkbox size="small" checked={field.value} onChange={(e) => field.onChange(e.target.checked)} />}
              label="Необов'язковий"
            />
          )}
        />
      </Stack>
    </Box>
  )
}

/** Одиниці, згруповані підзаголовками (Маса, Об'єм…) — MUI Select приймає плаский список дітей. */
function unitOptions(units: UnitDto[]) {
  const items = []
  let current: UnitGroup | null = null
  for (const unit of units) {
    if (unit.group !== current) {
      current = unit.group
      items.push(<ListSubheader key={`group-${unit.group}`}>{UNIT_GROUP_LABELS[unit.group]}</ListSubheader>)
    }
    items.push(
      <MenuItem key={unit.id} value={unit.id}>
        {unit.abbreviation} — {unit.name}
      </MenuItem>,
    )
  }
  return items
}
