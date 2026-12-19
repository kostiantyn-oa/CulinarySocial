import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ResetPasswordPage() {
  return (
    <PagePlaceholder
      title="Новий пароль"
      route="/reset-password"
      access="public"
      stage={2}
      items={[
        "Форма нового пароля за токеном із листа",
      ]}
    />
  )
}
