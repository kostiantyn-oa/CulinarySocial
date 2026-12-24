import { useQuery } from '@tanstack/react-query'
import { menusApi } from '../../api/menus'
import { CardRow } from '../../components/CardRow'
import { PagedGrid } from '../../components/PagedGrid'
import { useCurrentUser } from '../auth/useCurrentUser'
import { MenuCard } from './MenuCard'

/** Вкладка «Сети меню» у профілі кухаря. */
export function UserMenus({ userName, isMe }: { userName: string; isMe: boolean }) {
  return (
    <PagedGrid
      queryKey={['menus', 'list', { author: userName }]}
      load={(params) => menusApi.list({ author: userName, ...params })}
      renderItem={(menu) => <MenuCard menu={menu} showAuthor={false} />}
      emptyText={isMe ? 'Ви ще не опублікували жодного сету меню.' : 'Сетів меню поки немає.'}
    />
  )
}

/** «Мої колекції» → збережені сети меню. */
export function SavedMenus() {
  const user = useCurrentUser()
  return (
    <PagedGrid
      queryKey={['menus', 'saved', { user: user?.id ?? null }]}
      load={menusApi.saved}
      renderItem={(menu) => <MenuCard menu={menu} />}
      emptyText="Збережених сетів ще немає. Натисніть «Зберегти» на сторінці сету — і він з'явиться тут."
    />
  )
}

/** Сторінка рецепта → «Входить у сети меню». Немає таких — блок не показується. */
export function MenusWithRecipe({ recipeId }: { recipeId: string }) {
  const { data } = useQuery({
    queryKey: ['menus', 'list', { recipeId }],
    queryFn: () => menusApi.list({ recipeId, pageSize: 4 }),
  })
  return <CardRow title="Входить у сети меню" items={data?.items ?? []} itemKey={(m) => m.id} renderItem={(m) => <MenuCard menu={m} />} />
}
