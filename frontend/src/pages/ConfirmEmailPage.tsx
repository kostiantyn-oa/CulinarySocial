import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ConfirmEmailPage() {
  return (
    <PagePlaceholder
      title="Підтвердження пошти"
      route="/confirm-email"
      access="public"
      stage={2}
      items={[
        "Підтвердження email за токеном із листа",
      ]}
    />
  )
}
