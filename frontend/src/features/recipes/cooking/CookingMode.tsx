import { useState, type KeyboardEvent } from 'react'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import ArrowForwardOutlined from '@mui/icons-material/ArrowForwardOutlined'
import CheckOutlined from '@mui/icons-material/CheckOutlined'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import ListAltOutlined from '@mui/icons-material/ListAltOutlined'
import TimerOutlined from '@mui/icons-material/TimerOutlined'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Dialog from '@mui/material/Dialog'
import Drawer from '@mui/material/Drawer'
import IconButton from '@mui/material/IconButton'
import LinearProgress from '@mui/material/LinearProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import type { Theme } from '@mui/material/styles'
import { useWakeLock } from '../../../hooks/useWakeLock'
import { formatTimer } from '../page/format'
import { StepTimer } from '../page/StepTimer'
import { CookingIngredientsList } from './CookingIngredientsList'
import type { CookingIngredients, RecipeStep } from './cookingTypes'
import type { StepTimers } from './useStepTimers'

interface CookingModeProps {
  title: string
  steps: RecipeStep[]
  /** Номер відкритого кроку, від 1 */
  current: number
  timers: StepTimers
  ingredients: CookingIngredients
  onStep: (step: number) => void
  onClose: () => void
  /** Натиснули «Готово» на останньому кроці */
  onFinish: () => void
}

/** Режим готування: один крок на весь екран, великий шрифт і кнопки, екран не гасне. */
export function CookingMode({ title, steps, current, timers, ingredients, onStep, onClose, onFinish }: CookingModeProps) {
  const wakeLock = useWakeLock()
  const isWide = useMediaQuery((theme: Theme) => theme.breakpoints.up('md'))
  const [showIngredients, setShowIngredients] = useState(false)
  const step = steps[current - 1]!
  const isLast = current === steps.length
  const next = () => (isLast ? onFinish() : onStep(current + 1))

  // Таймери інших кроків: запущені й ті, що вже продзвеніли
  const otherTimers = steps.filter((s) => {
    const timer = s.id === step.id ? null : timers.get(s)
    return timer !== null && (timer.endAt !== null || timer.remaining === 0)
  })

  const onKeyDown = (event: KeyboardEvent) => {
    if (showIngredients) return
    if (event.key === 'ArrowRight' && !isLast) onStep(current + 1)
    if (event.key === 'ArrowLeft' && current > 1) onStep(current - 1)
  }

  return (
    <Dialog open fullScreen onClose={onClose} onKeyDown={onKeyDown} aria-label={`Режим готування: ${title}`} sx={{ displayPrint: 'none', '& .MuiDialog-paper': { border: 0, borderRadius: 0 } }}>
      <Stack sx={{ height: '100%', bgcolor: 'background.default' }}>
        <Stack direction="row" spacing={1} sx={{ alignItems: 'center', px: { xs: 2, md: 3 }, py: 1 }}>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Typography noWrap sx={{ fontWeight: 600 }}>
              {title}
            </Typography>
            <Typography variant="body2" color="textSecondary">
              Крок {current} з {steps.length}
            </Typography>
          </Box>
          {!isWide && (
            <Button startIcon={<ListAltOutlined />} onClick={() => setShowIngredients(true)}>
              Інгредієнти
            </Button>
          )}
          <IconButton onClick={onClose} aria-label="Закрити режим готування">
            <CloseOutlined />
          </IconButton>
        </Stack>
        <LinearProgress variant="determinate" value={(current / steps.length) * 100} aria-label={`Крок ${current} з ${steps.length}`} />

        <Box sx={{ flex: 1, minHeight: 0, display: 'flex' }}>
          {isWide && (
            <Box component="aside" sx={{ width: 340, flexShrink: 0, overflowY: 'auto', p: 3, borderRight: 1, borderColor: 'divider' }}>
              <CookingIngredientsList {...ingredients} />
            </Box>
          )}
          <Box key={step.id} component="main" sx={{ flex: 1, minWidth: 0, overflowY: 'auto', px: { xs: 2, md: 6 }, py: { xs: 3, md: 5 } }}>
            <Stack spacing={3} sx={{ maxWidth: 860, mx: 'auto' }}>
              {otherTimers.length > 0 && (
                <Stack direction="row" spacing={1} useFlexGap role="group" aria-label="Таймери інших кроків" sx={{ flexWrap: 'wrap' }}>
                  {otherTimers.map((s) => {
                    const { remaining } = timers.get(s)!
                    return (
                      <Chip
                        key={s.id}
                        icon={<TimerOutlined />}
                        color={remaining === 0 ? 'success' : 'default'}
                        label={`Крок ${s.number}: ${remaining === 0 ? 'час вийшов!' : formatTimer(remaining)}`}
                        onClick={() => onStep(s.number)}
                        sx={{ fontVariantNumeric: 'tabular-nums', height: 40, fontSize: '1rem' }}
                      />
                    )
                  })}
                </Stack>
              )}
              <Typography aria-live="polite" sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere', fontSize: { xs: '1.5rem', md: '2rem' }, lineHeight: 1.5 }}>
                {step.text}
              </Typography>
              <StepTimer step={step} timers={timers} large />
              {step.image && (
                <Box
                  component="img"
                  src={step.image.url}
                  alt={`Крок ${step.number}`}
                  sx={{ display: 'block', maxWidth: '100%', maxHeight: '55vh', objectFit: 'contain', borderRadius: 1, alignSelf: 'flex-start' }}
                />
              )}
              {wakeLock !== 'active' && (
                <Typography variant="body2" color="textSecondary">
                  Браузер не дозволив тримати екран увімкненим: він може згаснути за налаштуваннями пристрою.
                </Typography>
              )}
            </Stack>
          </Box>
        </Box>

        <Stack direction="row" spacing={2} sx={{ p: 2, borderTop: 1, borderColor: 'divider' }}>
          <Button size="large" variant="outlined" startIcon={<ArrowBackOutlined />} disabled={current === 1} onClick={() => onStep(current - 1)} sx={{ flex: 1, minHeight: 56 }}>
            Назад
          </Button>
          <Button size="large" variant="contained" endIcon={isLast ? <CheckOutlined /> : <ArrowForwardOutlined />} onClick={next} autoFocus sx={{ flex: 2, minHeight: 56 }}>
            {isLast ? 'Готово' : 'Далі'}
          </Button>
        </Stack>
      </Stack>

      <Drawer
        anchor="bottom"
        open={showIngredients && !isWide}
        onClose={() => setShowIngredients(false)}
        sx={{ zIndex: (theme) => theme.zIndex.modal + 1 }}
        slotProps={{ paper: { sx: { maxHeight: '80vh', p: 2 } } }}
      >
        <CookingIngredientsList {...ingredients} />
        <Button variant="outlined" onClick={() => setShowIngredients(false)} sx={{ mt: 2 }}>
          Закрити
        </Button>
      </Drawer>
    </Dialog>
  )
}
