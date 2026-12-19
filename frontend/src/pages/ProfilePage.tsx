import { PagePlaceholder } from '../components/PagePlaceholder'

export default function ProfilePage() {
  return (
    <PagePlaceholder
      title="Профіль"
      route="/u/:username"
      access="public"
      stage={5}
      items={[
        "Шапка профілю, закріплені фірмові рецепти",
        "Вкладки: Рецепти, Блог, Сети меню, Публічні колекції, Відгуки",
        "Власник бачить «Редагувати» і «Студія»",
      ]}
    />
  )
}
