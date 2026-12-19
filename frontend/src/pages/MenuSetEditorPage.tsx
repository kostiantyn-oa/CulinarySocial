import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MenuSetEditorPage() {
  return (
    <PagePlaceholder
      title="Конструктор сету меню"
      route="/menus/new, /menus/:id/edit"
      access="chef"
      stage={8}
      items={[
        "Секції, додавання рецептів через пошук",
        "Перетягування",
      ]}
    />
  )
}
