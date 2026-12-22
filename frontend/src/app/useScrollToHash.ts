import { useEffect, useRef } from 'react'
import { useLocation } from 'react-router-dom'

/**
 * Прокрутка до #id, коли блок завантажується пізніше за сторінку (відгуки, коментарі):
 * ScrollRestoration шукає елемент одразу після переходу, а його ще немає.
 * Спрацьовує один раз на перехід — оновлення даних не смикає сторінку.
 */
export function useScrollToHash(id: string, ready: boolean) {
  const { hash, key } = useLocation()
  const doneFor = useRef<string | null>(null)

  useEffect(() => {
    if (!ready || hash !== `#${id}` || doneFor.current === key) return
    doneFor.current = key
    document.getElementById(id)?.scrollIntoView()
  }, [id, ready, hash, key])
}
