import PauseOutlined from '@mui/icons-material/PauseOutlined'
import PlayArrowOutlined from '@mui/icons-material/PlayArrowOutlined'
import ReplayOutlined from '@mui/icons-material/ReplayOutlined'
import TimerOutlined from '@mui/icons-material/TimerOutlined'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import type { RecipeStep } from '../cooking/cookingTypes'
import type { StepTimers } from '../cooking/useStepTimers'
import { formatTimer } from './format'

interface StepTimerProps {
  step: RecipeStep
  timers: StepTimers
  /** Для режиму готування */
  large?: boolean
}

/** Кнопка таймера кроку; сам відлік — у useStepTimers. */
export function StepTimer({ step, timers, large = false }: StepTimerProps) {
  const timer = timers.get(step)
  if (!timer) return null

  const { remaining } = timer
  const running = timer.endAt !== null
  const started = running || remaining !== step.timerSeconds
  const size = large ? 'large' : 'small'

  return (
    <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', displayPrint: 'none' }}>
      {remaining === 0 ? (
        <Button size={size} color="success" variant="contained" startIcon={<TimerOutlined />} onClick={() => timers.reset(step)}>
          Готово!
        </Button>
      ) : (
        <Button
          size={size}
          variant={running ? 'contained' : 'outlined'}
          startIcon={running ? <PauseOutlined /> : started ? <PlayArrowOutlined /> : <TimerOutlined />}
          onClick={() => timers.toggle(step)}
          aria-label={running ? `Пауза, лишилось ${formatTimer(remaining)}` : `Запустити таймер ${formatTimer(remaining)}`}
          sx={{ fontVariantNumeric: 'tabular-nums', ...(large && { fontSize: '1.4rem', px: 3 }) }}
        >
          {formatTimer(remaining)}
        </Button>
      )}
      {started && !running && remaining > 0 && (
        <IconButton size={size} onClick={() => timers.reset(step)} aria-label="Скинути таймер">
          <ReplayOutlined fontSize={large ? 'medium' : 'small'} />
        </IconButton>
      )}
    </Stack>
  )
}
