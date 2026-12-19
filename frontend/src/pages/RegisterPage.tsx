import { PagePlaceholder } from '../components/PagePlaceholder'

export default function RegisterPage() {
  return (
    <PagePlaceholder
      title="Реєстрація"
      route="/register"
      access="public"
      stage={2}
      items={[
        "Email, пароль, @username, ім'я",
        "Реєстрація через Google",
      ]}
    />
  )
}
