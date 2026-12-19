import { PagePlaceholder } from '../components/PagePlaceholder'

export default function RecipePage() {
  return (
    <PagePlaceholder
      title="Рецепт"
      route="/recipes/:slug"
      access="public"
      stage={4}
      items={[
        "Галерея, автор, рейтинг, час, складність, бейджі",
        "Інгредієнти з перерахунком порцій, кроки з таймерами",
        "Режим готування, Culinary Assistant, відгуки, коментарі",
      ]}
    />
  )
}
