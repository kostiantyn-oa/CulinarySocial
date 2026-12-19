import { useQuery } from '@tanstack/react-query'
import { dictionariesApi } from '../../api/dictionaries'
import type { DictionaryType } from '../../api/types'

/** Довідники змінюються рідко: тримаємо в кеші, поки відкрита вкладка. */
const STATIC = { staleTime: Infinity, gcTime: Infinity } as const

export function useDictionary(type: DictionaryType) {
  return useQuery({ queryKey: ['dictionaries', type], queryFn: () => dictionariesApi.get(type), ...STATIC })
}

export function useUnits() {
  return useQuery({ queryKey: ['dictionaries', 'units'], queryFn: dictionariesApi.units, ...STATIC })
}

/** Назва алергену за кодом (gluten → «Глютен»). */
export function useAllergenNames() {
  const { data } = useDictionary('allergens')
  return (slug: string) => data?.find((a) => a.slug === slug)?.name ?? slug
}
