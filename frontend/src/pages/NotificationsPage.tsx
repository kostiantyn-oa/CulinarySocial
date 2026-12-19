import { PagePlaceholder } from '../components/PagePlaceholder'

export default function NotificationsPage() {
  return (
    <PagePlaceholder
      title="Сповіщення"
      route="/notifications"
      access="auth"
      stage={9}
      items={[
        "«Усі» / «Непрочитані»",
        "«Позначити все прочитаним»",
      ]}
    />
  )
}
