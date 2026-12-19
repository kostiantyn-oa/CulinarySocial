import { PagePlaceholder } from '../components/PagePlaceholder'

export default function BlogPostEditorPage() {
  return (
    <PagePlaceholder
      title="Редактор блог-поста"
      route="/blog/new, /blog/:id/edit"
      access="chef"
      stage={8}
      items={[
        "TinyMCE, обкладинка, теги",
        "Вставка рецептів, автозбереження",
      ]}
    />
  )
}
