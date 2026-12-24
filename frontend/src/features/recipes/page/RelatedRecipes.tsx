import type { RecipeCardDto } from '../../../api/types'
import { CardRow } from '../../../components/CardRow'
import { RecipeCard } from '../RecipeCard'

interface RelatedRecipesProps {
  title: string
  recipes: RecipeCardDto[]
  showAuthor?: boolean
  more?: { to: string; label: string }
}

/** Ряд карток рецептів: блоки головної, «Більше від автора», «Схожі». */
export function RelatedRecipes({ title, recipes, showAuthor = true, more }: RelatedRecipesProps) {
  return <CardRow title={title} items={recipes} itemKey={(r) => r.id} renderItem={(r) => <RecipeCard recipe={r} showAuthor={showAuthor} />} more={more} />
}
