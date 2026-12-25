import { useCallback } from 'react'
import { useQueryClient } from '@tanstack/react-query'

/** Після рішення: черги, лічильники вкладок і публічні сторінки мають показати новий стан. */
export function useModerated() {
  const queryClient = useQueryClient()
  return useCallback(() => {
    void queryClient.invalidateQueries({ queryKey: ['moderation'] })
    for (const key of ['recipes', 'posts', 'menus', 'comments', 'reviews', 'users', 'home', 'feed', 'ingredients'])
      void queryClient.invalidateQueries({ queryKey: [key], refetchType: 'none' })
  }, [queryClient])
}
