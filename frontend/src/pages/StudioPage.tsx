import { PagePlaceholder } from '../components/PagePlaceholder'

export default function StudioPage() {
  return (
    <PagePlaceholder
      title="Студія"
      route="/studio"
      access="auth"
      stage={8}
      items={[
        "Мої рецепти за статусом",
        "Для кухарів: Блог, Сети меню, Статистика з графіками",
      ]}
    />
  )
}
