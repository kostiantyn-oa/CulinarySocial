import { PagePlaceholder } from '../components/PagePlaceholder'

export default function CollectionPage() {
  return (
    <PagePlaceholder
      title="Колекція"
      route="/collections/:id"
      access="public"
      stage={6}
      items={[
        "Назва, опис, автор",
        "Сітка рецептів",
      ]}
    />
  )
}
