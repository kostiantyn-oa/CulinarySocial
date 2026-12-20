import { useCallback, useEffect, useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import type { Path, UseFormReturn } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../../../api/problem'
import { recipesApi } from '../../../api/recipes'
import type { RecipeEditorDto } from '../../../api/types'
import { rememberServerIds, toRequest, type RecipeFormValues, type ServerIds } from './formModel'
import { mapServerErrors } from './serverErrors'

export const AUTOSAVE_INTERVAL_MS = 30_000

export interface SaveState {
  phase: 'idle' | 'saving' | 'saved' | 'error'
  savedAt: Date | null
  message: string | null
}

export const editorQueryKey = (id: string) => ['recipes', 'edit', id] as const

/**
 * Збереження рецепта: вручну, автоматично кожні 30 с (лише чернетки) і перед публікацією.
 * «Брудність» рахуємо лічильником змін: якщо користувач друкував під час запиту,
 * після відповіді форма лишається незбереженою.
 */
export function useRecipeSaver(
  form: UseFormReturn<RecipeFormValues>,
  initial: RecipeEditorDto | null,
  ids: ServerIds,
  sessionKey: string,
) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [server, setServerState] = useState(initial)
  const [state, setState] = useState<SaveState>({ phase: 'idle', savedAt: null, message: null })
  const [dirty, setDirtyState] = useState(false)

  const serverRef = useRef(initial)
  const dirtyRef = useRef(false)
  const changes = useRef(0)
  const inFlight = useRef<Promise<RecipeEditorDto | null> | null>(null)

  const setServer = useCallback(
    (dto: RecipeEditorDto) => {
      serverRef.current = dto
      setServerState(dto)
      queryClient.setQueryData(editorQueryKey(dto.id), dto)
      // сторінка рецепта, Студія й каталог покажуть свіжі дані
      void queryClient.invalidateQueries({ queryKey: ['recipes', 'detail'] })
      void queryClient.invalidateQueries({ queryKey: ['recipes', 'catalog'] })
      void queryClient.invalidateQueries({ queryKey: ['studio'] })
    },
    [queryClient],
  )

  const setDirty = (value: boolean) => {
    dirtyRef.current = value
    setDirtyState(value)
  }

  useEffect(() => {
    const subscription = form.watch(() => {
      changes.current += 1
      dirtyRef.current = true
      setDirtyState(true)
    })
    return () => subscription.unsubscribe()
  }, [form])

  const save = useCallback(
    (mode: 'auto' | 'manual'): Promise<RecipeEditorDto | null> => {
      if (inFlight.current) return inFlight.current // друге збереження чекає на перше

      const values = form.getValues()
      if (values.title.trim() === '') {
        // без назви рецепт не створити — автозбереження просто чекає
        if (mode === 'manual') form.setError('title', { type: 'required', message: 'Вкажіть назву рецепта.' })
        return Promise.resolve(null)
      }

      const { body, sent } = toRequest(values, ids)
      const changesAtStart = changes.current
      setState((s) => ({ ...s, phase: 'saving' }))

      const run = (async () => {
        const current = serverRef.current
        try {
          const dto = current ? await recipesApi.update(current.id, body) : await recipesApi.create(body)
          rememberServerIds(dto, sent, ids)
          form.clearErrors()
          setServer(dto)
          if (changes.current === changesAtStart) {
            dirtyRef.current = false
            setDirtyState(false)
          }
          setState({ phase: 'saved', savedAt: new Date(), message: null })
          if (!current) {
            // той самий екземпляр редактора лишається (sessionKey), змінюється лише адреса
            navigate(`/recipes/${dto.id}/edit`, { replace: true, state: { editorSession: sessionKey } })
          }
          return dto
        } catch (error) {
          const problem = getProblem(error)
          let message = getErrorMessage(error)
          if (problem?.errors) {
            form.clearErrors()
            const mapped = mapServerErrors(problem.errors, sent)
            for (const [path, text] of mapped.fields) {
              form.setError(path as Path<RecipeFormValues>, { type: 'server', message: text })
            }
            message = mapped.general[0] ?? 'Не збережено: виправте позначені поля.'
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
    [form, ids, navigate, sessionKey, setServer],
  )

  // Автозбереження: лише чернетки — опублікований рецепт не повинен змінюватися на сайті напівготовим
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
