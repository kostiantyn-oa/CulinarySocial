import { PagePlaceholder } from '../components/PagePlaceholder'

export default function VerificationPage() {
  return (
    <PagePlaceholder
      title="Заявка на верифікацію"
      route="/verification"
      access="auth"
      stage={8}
      items={[
        "Перевірка умов, форма заявки",
        "Статус і коментар модератора",
      ]}
    />
  )
}
