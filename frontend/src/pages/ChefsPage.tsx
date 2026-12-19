import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ChefsPage() {
  return (
    <PagePlaceholder
      title="Кухарі"
      route="/chefs"
      access="public"
      stage={8}
      items={[
        "Каталог верифікованих кухарів",
        "Пошук і фільтр за спеціалізацією",
      ]}
    />
  )
}
