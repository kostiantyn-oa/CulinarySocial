import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MenuSetPage() {
  return (
    <PagePlaceholder
      title="Сет меню"
      route="/menus/:slug"
      access="public"
      stage={8}
      items={[
        "Секції з рецептами, загальний час",
        "Масштабування на N гостей",
        "«Сформувати список покупок»",
      ]}
    />
  )
}
