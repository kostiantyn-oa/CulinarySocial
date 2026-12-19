import { PagePlaceholder } from '../components/PagePlaceholder'

export default function RulesPage() {
  return (
    <PagePlaceholder
      title="Правила спільноти"
      route="/rules"
      access="public"
      stage={11}
      items={[
        "Правила публікації, відгуків і коментарів",
      ]}
    />
  )
}
