import { useSearchParams } from 'react-router-dom'
import type { ContentStatus } from '../../api/types'

const isStatus = (value: string | null): value is ContentStatus => value === 'Draft' || value === 'Published' || value === 'Hidden'

/** Статус і сторінка списку Студії — в URL: «Назад» повертає туди ж. Розділ (?section=) зберігається. */
export function useStudioParams() {
  const [params, setParams] = useSearchParams()
  const statusParam = params.get('status')
  const status = isStatus(statusParam) ? statusParam : undefined
  const page = Math.max(1, Number(params.get('page')) || 1)

  const setStatus = (value: ContentStatus | undefined) => {
    const next = new URLSearchParams(params)
    next.delete('page')
    if (value) next.set('status', value)
    else next.delete('status')
    setParams(next)
  }
  const setPage = (value: number) => {
    const next = new URLSearchParams(params)
    if (value === 1) next.delete('page')
    else next.set('page', String(value))
    setParams(next)
  }
  return { status, page, setStatus, setPage }
}
