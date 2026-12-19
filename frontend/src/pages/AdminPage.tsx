import { PagePlaceholder } from '../components/PagePlaceholder'

export default function AdminPage() {
  return (
    <PagePlaceholder
      title="Адмін-панель"
      route="/admin"
      access="admin"
      stage={10}
      items={[
        "Дашборд, користувачі й ролі",
        "Довідники, налаштування Culinary Assistant",
      ]}
    />
  )
}
