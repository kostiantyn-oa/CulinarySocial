import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MyVersionsPage() {
  return (
    <PagePlaceholder
      title="Мої версії рецептів"
      route="/my-versions"
      access="auth"
      stage={7}
      items={[
        "Список збережених адаптацій",
      ]}
    />
  )
}
