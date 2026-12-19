import Stack from '@mui/material/Stack'
import { ApiStatus } from '../components/ApiStatus'
import { PagePlaceholder } from '../components/PagePlaceholder'
import { Stage3Demo } from '../components/Stage3Demo'
import { ThemePreview } from '../components/ThemePreview'

export default function HomePage() {
  return (
    <PagePlaceholder
      title="Головна"
      route="/"
      access="public"
      stage={5}
      items={[
        "Пошук і поле «Що є в холодильнику?»",
        "Фірмові рецепти, популярне за тиждень, нове від кухарів",
        "Сети меню, блоги, топ авторів",
        "Для авторизованих — «Нове від ваших підписок»",
      ]}
    >
      {/* Тимчасово: перевірка проксі, компонентів етапу 3 і теми (приберемо на етапі 5) */}
      <Stack direction="row">
        <ApiStatus />
      </Stack>
      <Stage3Demo />
      <ThemePreview />
    </PagePlaceholder>
  )
}
