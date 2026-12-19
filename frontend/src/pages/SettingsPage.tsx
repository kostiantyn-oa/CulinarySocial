import { PagePlaceholder } from '../components/PagePlaceholder'

export default function SettingsPage() {
  return (
    <PagePlaceholder
      title="Налаштування"
      route="/settings"
      access="auth"
      stage={5}
      items={[
        "Профіль, харчовий профіль",
        "Акаунт і безпека, сповіщення",
        "Вигляд (режим і акцент)",
      ]}
    />
  )
}
