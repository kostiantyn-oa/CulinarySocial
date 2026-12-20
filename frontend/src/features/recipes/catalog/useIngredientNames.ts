import { useQuery } from '@tanstack/react-query'
import { dictionariesApi } from '../../../api/dictionaries'

/** Назви інгредієнтів для фільтрів «містить / не містить», яких у URL лише id. */
export function useIngredientNames(ids: string[]) {
  const sorted = [...ids].sort()
  const { data = [] } = useQuery({
    queryKey: ['ingredients', 'byIds', sorted],
    queryFn: () => dictionariesApi.ingredientsByIds(sorted),
    enabled: sorted.length > 0,
    staleTime: Infinity,
  })
  return (id: string) => data.find((i) => i.id === id)?.name ?? '…'
}
