import { QueryClient } from '@tanstack/react-query'

/** Кеш серверних даних (React Query): довідники, рецепти, стрічка. */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
})
