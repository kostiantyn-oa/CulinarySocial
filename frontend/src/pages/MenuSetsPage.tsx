import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MenuSetsPage() {
  return (
    <PagePlaceholder
      title="Сети меню"
      route="/menus"
      access="public"
      stage={8}
      items={[
        "Каталог авторських сетів меню",
      ]}
    />
  )
}
