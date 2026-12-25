import { useQuery } from '@tanstack/react-query'
import { notificationsApi } from '../../api/notifications'

/** Специфікація: опитування кожні 30 секунд (SignalR — можливе розширення). */
export const POLL_INTERVAL = 30_000

/**
 * Кількість непрочитаних. У фоновій вкладці опитування зупиняється само (усталено в React Query),
 * а після повернення на вкладку лічильник оновлюється одразу. Дзвіночок і сторінка ділять один запит.
 */
export function useUnreadCount(userId: string | undefined): number {
  const { data } = useQuery({
    queryKey: ['notifications', 'unread', userId],
    queryFn: () => notificationsApi.unreadCount(),
    enabled: userId !== undefined,
    refetchInterval: POLL_INTERVAL,
    refetchOnWindowFocus: 'always',
  })
  return data ?? 0
}
