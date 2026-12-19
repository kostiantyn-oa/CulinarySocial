import { useEffect, useState } from 'react'

/** Значення, що оновлюється лише після паузи у введенні — щоб не слати запит на кожну літеру. */
export function useDebouncedValue<T>(value: T, delayMs = 250): T {
  const [debounced, setDebounced] = useState(value)

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delayMs)
    return () => clearTimeout(timer)
  }, [value, delayMs])

  return debounced
}
