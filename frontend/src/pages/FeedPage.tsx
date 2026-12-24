import type { ReactNode } from 'react'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { feedApi } from '../api/feed'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useAuth } from '../features/auth/useAuth'
import { FeedCard } from '../features/feed/FeedCard'
import { feedItemKey } from '../features/feed/feedItemKey'
import { InfiniteGrid } from '../features/feed/InfiniteGrid'
import { RecipeCard } from '../features/recipes/RecipeCard'

/** Стрічка /feed: «Підписки» (хронологія) і «Популярне» (бали за 7 днів). Вкладка — в URL. */
export default function FeedPage() {
  const { user } = useAuth()
  const [searchParams, setSearchParams] = useSearchParams()
  const tab = searchParams.get('tab') === 'popular' ? 'popular' : 'following'
  useDocumentTitle('Стрічка')

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1">
        Стрічка
      </Typography>
      <Tabs value={tab} onChange={(_, value: string) => setSearchParams(value === 'popular' ? { tab: value } : {}, { replace: true })}>
        <Tab value="following" label="Підписки" />
        <Tab value="popular" label="Популярне" />
      </Tabs>

      {tab === 'following' ? (
        <InfiniteGrid
          key="following"
          queryKey={['feed', 'following', user?.id]}
          fetchPage={feedApi.following}
          itemKey={feedItemKey}
          renderItem={(item) => <FeedCard item={item} />}
          empty={
            <EmptyFeed text="Тут з'являтимуться нові рецепти, пости й сети меню авторів, на яких ви підписані. Підписатися можна в профілі автора або на сторінці його рецепта.">
              <Button variant="contained" onClick={() => setSearchParams({ tab: 'popular' }, { replace: true })}>
                Переглянути популярне
              </Button>
            </EmptyFeed>
          }
        />
      ) : (
        <InfiniteGrid
          key="popular"
          queryKey={['feed', 'popular']}
          fetchPage={feedApi.popular}
          itemKey={(recipe) => recipe.id}
          renderItem={(recipe) => <RecipeCard recipe={recipe} />}
          empty={
            <EmptyFeed text="За останній тиждень ще ніхто не ставив лайків і не ділився фото страв.">
              <Button variant="contained" component={RouterLink} to="/recipes">
                До каталогу
              </Button>
            </EmptyFeed>
          }
        />
      )}
    </Stack>
  )
}

function EmptyFeed({ text, children }: { text: string; children: ReactNode }) {
  return (
    <Stack spacing={2} sx={{ alignItems: 'center', textAlign: 'center', py: 6 }}>
      <Typography color="textSecondary" sx={{ maxWidth: 480 }}>
        {text}
      </Typography>
      {children}
    </Stack>
  )
}
