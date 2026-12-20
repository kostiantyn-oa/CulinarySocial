import { useEffect, useState } from 'react'
import PauseOutlined from '@mui/icons-material/PauseOutlined'
import PlayArrowOutlined from '@mui/icons-material/PlayArrowOutlined'
import ReplayOutlined from '@mui/icons-material/ReplayOutlined'
import TimerOutlined from '@mui/icons-material/TimerOutlined'
import Button from '@mui/material/Button'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import { useNotify } from '../../../components/notify/useNotify'
import { formatTimer } from './format'

/** Три короткі сигнали (Web Audio) і вібрація на телефоні. */
function signal() {
  try {
    const context = new AudioContext()
    for (let i = 0; i < 3; i++) {
      const oscillator = context.createOscillator()
      const gain = context.createGain()
      oscillator.frequency.value = 880
      gain.gain.value = 0.2
      oscillator.connect(gain).connect(context.destination)
      oscillator.start(context.currentTime + i * 0.35)
      oscillator.stop(context.currentTime + i * 0.35 + 0.2)
    }
    window.setTimeout(() => void context.close(), 1500)
  } catch {
    // звук недоступний — лишається повідомлення
  }
  navigator.vibrate?.([200, 100, 200, 100, 200])
}

/**
 * Таймер кроку. Рахує від моменту завершення (endAt), а не «мінус секунда щотику» —
 * так він не відстає, коли вкладка у фоні й браузер пригальмовує setInterval.
 */
export function StepTimer({ seconds, stepNumber }: { seconds: number; stepNumber: number }) {
  const notify = useNotify()
  const [remaining, setRemaining] = useState(seconds)
  const [endAt, setEndAt] = useState<number | null>(null)

  useEffect(() => {
    if (endAt === null) return
    const tick = () => {
      const left = Math.ceil((endAt - Date.now()) / 1000)
      if (left <= 0) {
        setRemaining(0)
        setEndAt(null)
        signal()
        notify(`Крок ${stepNumber}: час вийшов!`, { severity: 'success', autoHideDuration: null })
      } else {
        setRemaining(left)
      }
    }
    const timer = window.setInterval(tick, 250)
    return () => window.clearInterval(timer)
  }, [endAt, notify, stepNumber])

  const running = endAt !== null
  const done = remaining === 0
  const started = running || remaining !== seconds

  return (
    <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', displayPrint: 'none' }}>
      {done ? (
        <Button size="small" color="success" variant="contained" startIcon={<TimerOutlined />} onClick={() => setRemaining(seconds)}>
          Готово!
        </Button>
      ) : (
        <Button
          size="small"
          variant={running ? 'contained' : 'outlined'}
          startIcon={running ? <PauseOutlined /> : started ? <PlayArrowOutlined /> : <TimerOutlined />}
          onClick={() => {
            if (running) {
              setEndAt(null) // пауза: залишок уже в remaining
            } else {
              setEndAt(Date.now() + remaining * 1000)
            }
          }}
          aria-label={running ? `Пауза, лишилось ${formatTimer(remaining)}` : `Запустити таймер ${formatTimer(remaining)}`}
          sx={{ fontVariantNumeric: 'tabular-nums' }}
        >
          {formatTimer(remaining)}
        </Button>
      )}
      {started && !running && (
        <IconButton size="small" onClick={() => setRemaining(seconds)} aria-label="Скинути таймер">
          <ReplayOutlined fontSize="small" />
        </IconButton>
      )}
    </Stack>
  )
}
