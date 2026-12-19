import { QueryClient } from '@tanstack/react-query'

/** Кеш серверних даних (React Query). Використовуватиметься з етапу 3 для довідників, рецептів тощо. */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
})
