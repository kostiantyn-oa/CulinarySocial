import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MyVersionPage() {
  return (
    <PagePlaceholder
      title="Моя версія рецепта"
      route="/my-versions/:id"
      access="auth"
      stage={7}
      items={[
        "Рецепт із підсвіченими змінами, нотатки",
        "Посилання на оригінал",
      ]}
    />
  )
}
