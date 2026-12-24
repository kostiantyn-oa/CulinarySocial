import { useCallback, useEffect, useRef, useState } from 'react'
import type { FieldValues, UseFormReturn } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../../api/problem'

export const AUTOSAVE_INTERVAL_MS = 30_000

export interface SaveState {
  phase: 'idle' | 'saving' | 'saved' | 'error'
  savedAt: Date | null
  message: string | null
}

interface DraftDto {
  id: string
  status: 'Draft' | 'Published' | 'Hidden'
}

interface DraftSaverOptions<TValues extends FieldValues, TDto extends DraftDto> {
  form: UseFormReturn<TValues>
  initial: TDto | null
  sessionKey: string
  /** Чи вистачає даних для запиту; у ручному режимі показує помилку в полі */
  canSave: (values: TValues, mode: 'auto' | 'manual') => boolean
  /** Створити або оновити */
  persist: (values: TValues, current: TDto | null) => Promise<TDto>
  /** Помилки бекенда → поля форми; повертає помилку, яка не належить жодному полю */
  showErrors: (errors: Record<string, string[]>) => string | undefined
  /** Нова відповідь сервера: оновити кеш запитів */
  onServer: (dto: TDto) => void
  editPath: (dto: TDto) => string
}

/**
 * Збереження в редакторах (рецепт, пост, сет меню): вручну, автоматично кожні 30 с (лише чернетки)
 * і перед публікацією. «Брудність» рахуємо лічильником змін: якщо користувач друкував під час запиту,
 * після відповіді форма лишається незбереженою.
 */
export function useDraftSaver<TValues extends FieldValues, TDto extends DraftDto>(options: DraftSaverOptions<TValues, TDto>) {
  const { form, initial, sessionKey } = options
  const navigate = useNavigate()
  const [server, setServerState] = useState(initial)
  const [state, setState] = useState<SaveState>({ phase: 'idle', savedAt: null, message: null })
  const [dirty, setDirtyState] = useState(false)

  const serverRef = useRef(initial)
  const dirtyRef = useRef(false)
  const changes = useRef(0)
  const inFlight = useRef<Promise<TDto | null> | null>(null)

  // Функції з параметрів щоразу нові — тримаємо останні, щоб не перезапускати таймер автозбереження
  const latest = useRef(options)
  useEffect(() => {
    latest.current = options
  })

  const setServer = useCallback((dto: TDto) => {
    serverRef.current = dto
    setServerState(dto)
    latest.current.onServer(dto)
  }, [])

  const setDirty = useCallback((value: boolean) => {
    dirtyRef.current = value
    setDirtyState(value)
  }, [])

  useEffect(() => {
    const subscription = form.watch(() => {
      changes.current += 1
      setDirty(true)
    })
    return () => subscription.unsubscribe()
  }, [form, setDirty])

  const save = useCallback(
    (mode: 'auto' | 'manual'): Promise<TDto | null> => {
      if (inFlight.current) return inFlight.current // друге збереження чекає на перше

      const values = form.getValues()
      if (!latest.current.canSave(values, mode)) return Promise.resolve(null)

      const changesAtStart = changes.current
      setState((s) => ({ ...s, phase: 'saving' }))

      const run = (async () => {
        const current = serverRef.current
        try {
          const dto = await latest.current.persist(values, current)
          form.clearErrors()
          setServer(dto)
          if (changes.current === changesAtStart) setDirty(false)
          setState({ phase: 'saved', savedAt: new Date(), message: null })
          if (!current) {
            // той самий екземпляр редактора лишається (sessionKey), змінюється лише адреса
            navigate(latest.current.editPath(dto), { replace: true, state: { editorSession: sessionKey } })
          }
          return dto
        } catch (error) {
          const problem = getProblem(error)
          let message = getErrorMessage(error)
          if (problem?.errors) {
            form.clearErrors()
            message = latest.current.showErrors(problem.errors) ?? 'Не збережено: виправте позначені поля.'
          }
          setState((s) => ({ phase: 'error', savedAt: s.savedAt, message }))
          return null
        } finally {
          inFlight.current = null
        }
      })()

      inFlight.current = run
      return run
    },
    [form, navigate, sessionKey, setServer, setDirty],
  )

  // Автозбереження: лише чернетки — опубліковане не повинно змінюватися на сайті напівготовим
  useEffect(() => {
    const timer = window.setInterval(() => {
      const status = serverRef.current?.status ?? 'Draft'
      if (dirtyRef.current && status === 'Draft') void save('auto')
    }, AUTOSAVE_INTERVAL_MS)
    return () => window.clearInterval(timer)
  }, [save])

  // Закриття вкладки з незбереженими змінами
  useEffect(() => {
    if (!dirty) return
    const handler = (event: BeforeUnloadEvent) => event.preventDefault()
    window.addEventListener('beforeunload', handler)
    return () => window.removeEventListener('beforeunload', handler)
  }, [dirty])

  return { server, setServer, state, dirty, dirtyRef, save, markClean: () => setDirty(false) }
}
