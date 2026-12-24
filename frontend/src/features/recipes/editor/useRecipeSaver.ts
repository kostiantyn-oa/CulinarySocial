import { useRef } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import type { Path, UseFormReturn } from 'react-hook-form'
import { recipesApi } from '../../../api/recipes'
import type { RecipeEditorDto } from '../../../api/types'
import { useDraftSaver } from '../../editor/useDraftSaver'
import { rememberServerIds, toRequest, type RecipeFormValues, type SentShape, type ServerIds } from './formModel'
import { mapServerErrors } from './serverErrors'

export const editorQueryKey = (id: string) => ['recipes', 'edit', id] as const

/** Збереження рецепта поверх спільного useDraftSaver: id рядків і помилки в рядках інгредієнтів та кроків. */
export function useRecipeSaver(
  form: UseFormReturn<RecipeFormValues>,
  initial: RecipeEditorDto | null,
  ids: ServerIds,
  sessionKey: string,
) {
  const queryClient = useQueryClient()
  // що саме було надіслано: порожні рядки пропускаються, тож індекси помилок треба перерахувати
  const sentRef = useRef<SentShape | null>(null)

  return useDraftSaver<RecipeFormValues, RecipeEditorDto>({
    form,
    initial,
    sessionKey,
    editPath: (dto) => `/recipes/${dto.id}/edit`,
    canSave: (values, mode) => {
      if (values.title.trim() !== '') return true
      // без назви рецепт не створити — автозбереження просто чекає
      if (mode === 'manual') form.setError('title', { type: 'required', message: 'Вкажіть назву рецепта.' })
      return false
    },
    persist: async (values, current) => {
      const { body, sent } = toRequest(values, ids)
      sentRef.current = sent
      const dto = current ? await recipesApi.update(current.id, body) : await recipesApi.create(body)
      rememberServerIds(dto, sent, ids)
      return dto
    },
    showErrors: (errors) => {
      if (!sentRef.current) return undefined
      const mapped = mapServerErrors(errors, sentRef.current)
      for (const [path, text] of mapped.fields) {
        form.setError(path as Path<RecipeFormValues>, { type: 'server', message: text })
      }
      return mapped.general[0]
    },
    onServer: (dto) => {
      queryClient.setQueryData(editorQueryKey(dto.id), dto)
      // сторінка рецепта, Студія й каталог покажуть свіжі дані
      void queryClient.invalidateQueries({ queryKey: ['recipes', 'detail'] })
      void queryClient.invalidateQueries({ queryKey: ['recipes', 'catalog'] })
      void queryClient.invalidateQueries({ queryKey: ['studio'] })
    },
  })
}
