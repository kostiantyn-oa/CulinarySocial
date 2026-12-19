import { PagePlaceholder } from '../components/PagePlaceholder'

export default function BlogPostPage() {
  return (
    <PagePlaceholder
      title="Пост блогу"
      route="/blog/:slug"
      access="public"
      stage={8}
      items={[
        "Пост із вбудованими рецептами",
        "Лайк, коментарі",
      ]}
    />
  )
}
