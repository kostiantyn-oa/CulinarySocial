import { PagePlaceholder } from '../components/PagePlaceholder'

export default function RecipesCatalogPage() {
  return (
    <PagePlaceholder
      title="Каталог рецептів"
      route="/recipes"
      access="public"
      stage={4}
      items={[
        "Панель фільтрів (категорія, кухня, складність, час, дієта, алергени…)",
        "Сітка карток, сортування, пагінація",
        "Фільтри зберігаються в URL",
      ]}
    />
  )
}
