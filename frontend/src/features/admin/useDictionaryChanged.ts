import { useCallback } from 'react'
import { useQueryClient } from '@tanstack/react-query'

/** Після правки довідника: таблиця, фільтри каталогу й форми мають побачити нові значення. */
export function useDictionaryChanged() {
  const queryClient = useQueryClient()
  return useCallback(() => {
    void queryClient.invalidateQueries({ queryKey: ['admin', 'dictionaries'] })
    void queryClient.invalidateQueries({ queryKey: ['dictionaries'] })
    for (const key of ['ingredients', 'recipes', 'menus', 'posts']) void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
  }, [queryClient])
}
