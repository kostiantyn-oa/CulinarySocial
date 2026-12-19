import { PagePlaceholder } from '../components/PagePlaceholder'

export default function RecipeEditorPage() {
  return (
    <PagePlaceholder
      title="Редактор рецепта"
      route="/recipes/new, /recipes/:id/edit"
      access="auth"
      stage={4}
      items={[
        "Секції рецепта, автозбереження кожні 30 с",
        "Автодоповнення інгредієнтів, перетягування (dnd-kit)",
        "Перемикач «Фірмовий» з лічильником, попередній перегляд",
      ]}
    />
  )
}
