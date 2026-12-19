import { PagePlaceholder } from '../components/PagePlaceholder'

export default function FeedPage() {
  return (
    <PagePlaceholder
      title="Стрічка"
      route="/feed"
      access="auth"
      stage={5}
      items={[
        "Вкладки «Підписки» і «Популярне»",
        "Нескінченне прокручування",
      ]}
    />
  )
}
