import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { AssistantMeta, AssistantQuotaDto } from '../../api/types'

export const QUOTA_KEY = ['assistant', 'quota'] as const

/** Запит до помічника. Після відповіді оновлює лічильник запитів: із meta або, якщо сталася помилка, з бекенда. */
export function useAssistantRequest<TArgs, TResult extends { meta: AssistantMeta | null }>(request: (args: TArgs) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSuccess: ({ meta }) => {
      if (meta) {
        queryClient.setQueryData<AssistantQuotaDto>(QUOTA_KEY, (old) => (old ? { ...old, remaining: meta.remaining } : old))
      }
    },
    onError: () => void queryClient.invalidateQueries({ queryKey: QUOTA_KEY }),
  })
}
