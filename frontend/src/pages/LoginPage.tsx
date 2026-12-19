import { PagePlaceholder } from '../components/PagePlaceholder'

export default function LoginPage() {
  return (
    <PagePlaceholder
      title="Вхід"
      route="/login"
      access="public"
      stage={2}
      items={[
        "Email + пароль",
        "«Увійти через Google»",
        "Посилання на відновлення пароля",
      ]}
    />
  )
}
