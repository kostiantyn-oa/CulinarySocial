import MenuBookOutlined from '@mui/icons-material/MenuBookOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useNotify } from '../../../components/notify/useNotify'
import { CookingMode } from '../cooking/CookingMode'
import type { CookingIngredients, RecipeStep } from '../cooking/cookingTypes'
import { useCookingStep } from '../cooking/useCookingStep'
import { useStepTimers } from '../cooking/useStepTimers'
import { StepTimer } from './StepTimer'

interface StepsListProps {
  /** Назва страви — заголовок режиму готування */
  title: string
  steps: RecipeStep[]
  ingredients: CookingIngredients
}

/** Кроки з фото й таймерами та вхід у режим готування. Таймери спільні: запущений тут іде далі й там. */
export function StepsList({ title, steps, ingredients }: StepsListProps) {
  const notify = useNotify()
  const cooking = useCookingStep(steps.length)
  const timers = useStepTimers(steps, cooking.step !== null)

  return (
    <Box component="section">
      <Stack direction="row" useFlexGap sx={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1, mb: 2 }}>
        <Typography variant="h5" component="h2">
          Приготування
        </Typography>
        {steps.length > 0 && (
          <Button variant="contained" startIcon={<MenuBookOutlined />} onClick={cooking.open} sx={{ displayPrint: 'none' }}>
            Режим готування
          </Button>
        )}
      </Stack>
      <Stack component="ol" spacing={3} sx={{ listStyle: 'none', p: 0, m: 0 }}>
        {steps.map((step) => (
          <Box component="li" key={step.id} sx={{ display: 'flex', gap: 2, breakInside: 'avoid' }}>
            <Box
              aria-hidden
              sx={{ flexShrink: 0, width: 36, height: 36, borderRadius: 1, display: 'grid', placeItems: 'center', bgcolor: 'primary.main', color: 'primary.contrastText', fontWeight: 700 }}
            >
              {step.number}
            </Box>
            <Stack spacing={1.5} sx={{ flexGrow: 1, minWidth: 0 }}>
              <Typography component="p" sx={{ whiteSpace: 'pre-line', fontSize: '1.05rem', lineHeight: 1.7 }}>
                <Box component="span" sx={{ position: 'absolute', width: '1px', height: '1px', m: '-1px', p: 0, overflow: 'hidden', clip: 'rect(0 0 0 0)', whiteSpace: 'nowrap', border: 0 }}>
                  Крок {step.number}.{' '}
                </Box>
                {step.text}
              </Typography>
              <StepTimer step={step} timers={timers} />
              {step.image && (
                <Box
                  component="img"
                  src={step.image.url}
                  alt={`Крок ${step.number}`}
                  loading="lazy"
                  width={step.image.width}
                  height={step.image.height}
                  sx={{ display: 'block', width: '100%', maxWidth: 520, height: 'auto', borderRadius: 1 }}
                />
              )}
            </Stack>
          </Box>
        ))}
      </Stack>
      {cooking.step !== null && (
        <CookingMode
          title={title}
          steps={steps}
          current={cooking.step}
          timers={timers}
          ingredients={ingredients}
          onStep={cooking.goTo}
          onClose={cooking.close}
          onFinish={() => {
            cooking.close()
            notify('Смачного!', { severity: 'success' })
          }}
        />
      )}
    </Box>
  )
}
