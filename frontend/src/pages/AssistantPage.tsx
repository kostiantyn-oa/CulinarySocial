import { PagePlaceholder } from '../components/PagePlaceholder'

export default function AssistantPage() {
  return (
    <PagePlaceholder
      title="Що приготувати?"
      route="/assistant"
      access="public"
      stage={7}
      items={[
        "Вкладки: за описом, за залишками, за фото",
        "Пошук за залишками доступний гостям, ШІ — авторизованим",
      ]}
    />
  )
}
