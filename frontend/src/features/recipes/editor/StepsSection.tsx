import AddOutlined from '@mui/icons-material/AddOutlined'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import InputAdornment from '@mui/material/InputAdornment'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import { Controller, useFieldArray, useFormContext } from 'react-hook-form'
import { muiField } from '../../../components/form/muiField'
import { DragHandle } from '../../../components/sortable/DragHandle'
import { SortableList } from '../../../components/sortable/SortableList'
import { useSortableItem } from '../../../components/sortable/useSortableItem'
import { ImageUpload } from '../../media/ImageUpload'
import { emptyStep, type RecipeFormValues } from './formModel'
import { decimalOnly } from './numberInput'
import { SectionCard } from './SectionCard'

const MAX_STEPS = 40

export function StepsSection() {
  const { control } = useFormContext<RecipeFormValues>()
  const steps = useFieldArray({ control, name: 'steps', keyName: 'fieldId' })

  return (
    <SectionCard title="Кроки" hint="Таймер з'явиться кнопкою біля кроку на сторінці рецепта.">
      <SortableList ids={steps.fields.map((f) => f.fieldId)} onMove={steps.move}>
        {steps.fields.map((step, index) => (
          <StepCard
            key={step.fieldId}
            sortableId={step.fieldId}
            index={index}
            onRemove={() => (steps.fields.length > 1 ? steps.remove(index) : steps.update(index, emptyStep()))}
          />
        ))}
      </SortableList>

      <Box>
        <Button startIcon={<AddOutlined />} onClick={() => steps.append(emptyStep())} disabled={steps.fields.length >= MAX_STEPS}>
          Додати крок
        </Button>
      </Box>
    </SectionCard>
  )
}

function StepCard({ sortableId, index, onRemove }: { sortableId: string; index: number; onRemove: () => void }) {
  const {
    control,
    register,
    formState: { errors },
  } = useFormContext<RecipeFormValues>()
  const { setNodeRef, style, handleProps } = useSortableItem(sortableId)

  return (
    <Paper ref={setNodeRef} style={style} variant="outlined" sx={{ p: 2 }}>
      <Stack spacing={2}>
        <Stack direction="row" sx={{ alignItems: 'center', justifyContent: 'space-between' }}>
          <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
            <DragHandle {...handleProps} label={`Перемістити крок ${index + 1}`} />
            <Typography variant="subtitle1" component="h3">
              Крок {index + 1}
            </Typography>
          </Stack>
          <Tooltip title="Видалити крок">
            <IconButton onClick={onRemove} aria-label={`Видалити крок ${index + 1}`} size="small">
              <DeleteOutlined fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>
        <TextField
          label="Що робити"
          fullWidth
          multiline
          minRows={3}
          {...muiField(register(`steps.${index}.text`), errors.steps?.[index]?.text)}
          slotProps={{ htmlInput: { maxLength: 2000 } }}
        />

        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap', alignItems: 'flex-start' }}>
          <Controller
            control={control}
            name={`steps.${index}.timerMinutes`}
            render={({ field, fieldState }) => (
              <TextField
                label="Таймер"
                placeholder="—"
                sx={{ width: 160 }}
                value={field.value}
                onChange={(e) => field.onChange(decimalOnly(e.target.value))}
                onBlur={field.onBlur}
                inputRef={field.ref}
                error={Boolean(fieldState.error)}
                helperText={fieldState.error?.message}
                slotProps={{
                  htmlInput: { inputMode: 'decimal', maxLength: 6 },
                  input: { endAdornment: <InputAdornment position="end">хв</InputAdornment> },
                }}
              />
            )}
          />
          <Box sx={{ flexGrow: 1, minWidth: 200 }}>
            <Controller
              control={control}
              name={`steps.${index}.image`}
              render={({ field }) => (
                <ImageUpload label="Фото кроку" value={field.value} onChange={field.onChange} deleteOnRemove={false} compact />
              )}
            />
          </Box>
        </Box>
      </Stack>
    </Paper>
  )
}
