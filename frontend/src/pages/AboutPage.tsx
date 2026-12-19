import { PagePlaceholder } from '../components/PagePlaceholder'

export default function AboutPage() {
  return (
    <PagePlaceholder
      title="Про проєкт"
      route="/about"
      access="public"
      stage={11}
      items={[
        "Опис соцмережі та Culinary Assistant",
      ]}
    />
  )
}
