import { PagePlaceholder } from '../components/PagePlaceholder'

export default function BlogListPage() {
  return (
    <PagePlaceholder
      title="Блог"
      route="/blog"
      access="public"
      stage={8}
      items={[
        "Стрічка постів кухарів",
        "Фільтр за тегами",
      ]}
    />
  )
}
