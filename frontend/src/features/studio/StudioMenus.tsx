import { studioApi } from '../../api/studio'
import { MenuCard } from '../menus/MenuCard'
import { StudioContentList } from './StudioContentList'

/** Студія → «Сети меню»: власні сети кухаря. */
export function StudioMenus() {
  return (
    <StudioContentList
      name="menus"
      basePath="/menus"
      load={(params) => studioApi.menus(params).then((r) => ({ list: r.menus, counts: r.counts }))}
      renderCard={(menu, props) => <MenuCard menu={menu} showAuthor={false} {...props} />}
      emptyText="Сетів ще немає. Складіть меню на свято чи на тиждень зі своїх і чужих рецептів."
    />
  )
}
