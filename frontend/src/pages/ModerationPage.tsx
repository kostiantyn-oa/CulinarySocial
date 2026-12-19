import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ModerationPage() {
  return (
    <PagePlaceholder
      title="Панель модерації"
      route="/moderation"
      access="moderator"
      stage={10}
      items={[
        "Скарги, заявки на верифікацію",
        "Нові інгредієнти, журнал модерації",
      ]}
    />
  )
}
