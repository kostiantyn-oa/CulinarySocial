import { useCallback } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'

/**
 * Крок режиму готування в адресі (?cook=3): кнопка «Назад» на телефоні закриває режим, а не сторінку,
 * і після випадкового оновлення кухар лишається на тому самому кроці.
 */
export function useCookingStep(stepsCount: number) {
  const [params, setParams] = useSearchParams()
  const location = useLocation()
  const navigate = useNavigate()
  const requested = Number(params.get('cook'))
  const step = params.has('cook') && stepsCount > 0 ? Math.min(stepsCount, Math.max(1, Number.isInteger(requested) ? requested : 1)) : null
  const openedHere = (location.state as { cooking?: boolean } | null)?.cooking === true

  const withStep = useCallback(
    (value: number | null) => {
      const next = new URLSearchParams(params)
      if (value === null) next.delete('cook')
      else next.set('cook', String(value))
      return next
    },
    [params],
  )

  return {
    /** null — режим закрито */
    step,
    open: () => setParams(withStep(1), { state: { cooking: true }, preventScrollReset: true }),
    goTo: (value: number) => setParams(withStep(value), { replace: true, state: location.state, preventScrollReset: true }),
    close: () => {
      if (openedHere) navigate(-1)
      else setParams(withStep(null), { replace: true, preventScrollReset: true }) // відкрили за прямим посиланням
    },
  }
}
