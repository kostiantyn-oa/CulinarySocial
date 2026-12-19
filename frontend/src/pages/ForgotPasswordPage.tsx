import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ForgotPasswordPage() {
  return (
    <PagePlaceholder
      title="Відновлення пароля"
      route="/forgot-password"
      access="public"
      stage={2}
      items={[
        "Форма email для листа з посиланням (дійсне 1 годину)",
      ]}
    />
  )
}
