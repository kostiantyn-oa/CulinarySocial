import { PagePlaceholder } from '../components/PagePlaceholder'

export default function MyCollectionsPage() {
  return (
    <PagePlaceholder
      title="Мої колекції"
      route="/collections"
      access="auth"
      stage={6}
      items={[
        "Створення, редагування, приватність колекцій",
      ]}
    />
  )
}
