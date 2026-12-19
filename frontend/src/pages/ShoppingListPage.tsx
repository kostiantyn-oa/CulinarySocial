import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ShoppingListPage() {
  return (
    <PagePlaceholder
      title="Список покупок"
      route="/shopping-list"
      access="auth"
      stage={6}
      items={[
        "Групування за категоріями, галочки «куплено»",
        "Ручні пункти, «Очистити куплене», друк",
      ]}
    />
  )
}
