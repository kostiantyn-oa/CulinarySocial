import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useNotify } from '../../../components/notify/useNotify'
import type { RecipeStep } from './cookingTypes'

export interface TimerState {
  /** Секунди, що лишилися */
  remaining: number
  /** Момент завершення; null — пауза, ще не запущено або вже готово */
  endAt: number | null
}

export interface StepTimers {
  /** null — у кроку немає таймера */
  get: (step: RecipeStep) => TimerState | null
  toggle: (step: RecipeStep) => void
  reset: (step: RecipeStep) => void
}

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
 * Таймери всіх кроків разом: вони йдуть далі, коли кухар перейшов до іншого кроку чи відкрив режим готування.
 * Рахуємо від моменту завершення (endAt), а не «мінус секунда щотику» — так таймер не відстає,
 * коли вкладка у фоні й браузер пригальмовує setInterval.
 * @param quiet Режим готування відкрито: там є власна позначка, а повідомлення закрило б кнопку «Далі»
 */
export function useStepTimers(steps: RecipeStep[], quiet: boolean): StepTimers {
  const notify = useNotify()
  const [timers, setTimers] = useState<Record<string, TimerState>>({})
  // Останній стан для інтервалу: він живе довше за один рендер
  const latest = useRef(timers)

  const commit = useCallback((next: Record<string, TimerState>) => {
    latest.current = next
    setTimers(next)
  }, [])

  const running = Object.values(timers).some((t) => t.endAt !== null)
  useEffect(() => {
    if (!running) return
    const tick = () => {
      const now = Date.now()
      const next = { ...latest.current }
      const finished: string[] = []
      let changed = false
      for (const [id, timer] of Object.entries(next)) {
        if (timer.endAt === null) continue
        const remaining = Math.max(0, Math.ceil((timer.endAt - now) / 1000))
        if (remaining === timer.remaining) continue
        next[id] = { remaining, endAt: remaining === 0 ? null : timer.endAt }
        if (remaining === 0) finished.push(id)
        changed = true
      }
      if (!changed) return
      commit(next)
      if (finished.length === 0) return
      signal()
      if (quiet) return
      const numbers = steps.filter((s) => finished.includes(s.id)).map((s) => s.number)
      notify(`Крок ${numbers.join(', ')}: час вийшов!`, { severity: 'success', autoHideDuration: null })
    }
    const interval = window.setInterval(tick, 250)
    return () => window.clearInterval(interval)
  }, [running, commit, notify, steps, quiet])

  return useMemo(() => {
    const initial = (step: RecipeStep): TimerState => ({ remaining: step.timerSeconds ?? 0, endAt: null })
    return {
      get: (step) => (step.timerSeconds === null ? null : (timers[step.id] ?? initial(step))),
      toggle: (step) => {
        const { remaining, endAt } = latest.current[step.id] ?? initial(step)
        commit({ ...latest.current, [step.id]: { remaining, endAt: endAt === null ? Date.now() + remaining * 1000 : null } })
      },
      reset: (step) => commit({ ...latest.current, [step.id]: initial(step) }),
    }
  }, [timers, commit])
}
