import { useState } from 'react'
import EditOutlined from '@mui/icons-material/EditOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import PlaceOutlined from '@mui/icons-material/PlaceOutlined'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Alert from '@mui/material/Alert'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useParams, useSearchParams } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { usersApi } from '../api/users'
import type { PublicProfileDto } from '../api/types'
import { LoadError } from '../components/LoadError'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { UserPosts } from '../features/blog/UserPosts'
import { UserCollections } from '../features/collections/UserCollections'
import { SPECIALIZATION_LABELS } from '../features/chefs/chefLabels'
import { SignatureRecipes } from '../features/chefs/SignatureRecipes'
import { UserMenus } from '../features/menus/MenuLists'
import { ReportActions } from '../features/moderation/ReportActions'
import { RecipeCard } from '../features/recipes/RecipeCard'
import { UserReviewsList } from '../features/reviews/UserReviewsList'
import { FollowButton } from '../features/users/FollowButton'
import { FollowList } from '../features/users/FollowList'
import { SocialLinks } from '../features/users/SocialLinks'
import { plural } from '../lib/plural'

const RECIPES_PAGE_SIZE = 12

const TABS = [
  { value: 'recipes', label: 'Рецепти' },
  { value: 'blog', label: 'Блог' },
  { value: 'menus', label: 'Сети меню' },
  { value: 'reviews', label: 'Відгуки' },
  { value: 'collections', label: 'Колекції' },
  { value: 'followers', label: 'Підписники' },
  { value: 'following', label: 'Підписки' },
] as const
type TabValue = (typeof TABS)[number]['value']

/**
 * Профіль /u/:username. Вкладки «Блог» і «Сети меню» — лише в кухарів.
 */
export default function ProfilePage() {
  const { username = '' } = useParams()
  const [params, setParams] = useSearchParams()

  const { data: profile, isPending, isError, error, refetch } = useQuery({
    queryKey: ['users', username, 'profile'],
    queryFn: () => usersApi.profile(username),
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })

  useDocumentTitle(profile ? `${profile.displayName} (@${profile.userName})` : isError ? 'Профіль не знайдено' : undefined)

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження профілю" />
      </Box>
    )
  }
  if (isError) {
    return (
      <LoadError
        error={error}
        notFoundTitle="Користувача не знайдено"
        notFoundText="Можливо, він змінив @username або видалив акаунт."
        back={{ to: '/chefs', label: 'До кухарів' }}
        onRetry={() => void refetch()}
      />
    )
  }

  const visibleTabs = TABS.filter((t) => (t.value !== 'blog' && t.value !== 'menus') || profile.isVerified)
  const tab: TabValue = visibleTabs.find((t) => t.value === params.get('tab'))?.value ?? 'recipes'
  const setTab = (value: TabValue) => setParams(value === 'recipes' ? {} : { tab: value }, { replace: true })

  return (
    <Stack spacing={4}>
      <ProfileHeader profile={profile} onOpenTab={setTab} />
      {profile.isVerified && <SignatureRecipes userName={profile.userName} key={`s-${profile.userName}`} />}

      <Box>
        <Tabs value={tab} onChange={(_, v: TabValue) => setTab(v)} variant="scrollable" allowScrollButtonsMobile sx={{ mb: 3 }}>
          {visibleTabs.map((t) => (
            <Tab key={t.value} value={t.value} label={t.label} />
          ))}
        </Tabs>
        {tab === 'recipes' && <ProfileRecipes profile={profile} key={profile.userName} />}
        {tab === 'blog' && <UserPosts userName={profile.userName} isMe={profile.isMe} key={`b-${profile.userName}`} />}
        {tab === 'menus' && <UserMenus userName={profile.userName} isMe={profile.isMe} key={`m-${profile.userName}`} />}
        {tab === 'reviews' && <UserReviewsList userName={profile.userName} isMe={profile.isMe} key={`r-${profile.userName}`} />}
        {tab === 'collections' && <UserCollections userName={profile.userName} isMe={profile.isMe} key={`c-${profile.userName}`} />}
        {tab === 'followers' && <FollowList userName={profile.userName} direction="followers" key={`f-${profile.userName}`} />}
        {tab === 'following' && <FollowList userName={profile.userName} direction="following" key={`g-${profile.userName}`} />}
      </Box>
    </Stack>
  )
}

function ProfileHeader({ profile, onOpenTab }: { profile: PublicProfileDto; onOpenTab: (tab: TabValue) => void }) {
  // з днем місяць стоїть у родовому відмінку: «10 грудня 2026 р.»
  const joined = new Date(profile.joinedAt).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', year: 'numeric' })
  const { recipes, followers, following } = profile.counts
  const counts: { label: string; value: number; tab: TabValue }[] = [
    { label: plural(recipes, ['рецепт', 'рецепти', 'рецептів']), value: recipes, tab: 'recipes' },
    { label: plural(followers, ['підписник', 'підписники', 'підписників']), value: followers, tab: 'followers' },
    { label: plural(following, ['підписка', 'підписки', 'підписок']), value: following, tab: 'following' },
  ]

  return (
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3} sx={{ alignItems: { sm: 'flex-start' } }}>
      <Avatar variant="rounded" src={profile.avatarUrl ?? undefined} alt="" sx={{ width: 112, height: 112, fontSize: 44 }}>
        {profile.displayName.charAt(0).toUpperCase()}
      </Avatar>

      <Stack spacing={1.5} sx={{ flexGrow: 1, minWidth: 0 }}>
        <Stack direction="row" spacing={2} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
          <Typography variant="h4" component="h1" sx={{ fontWeight: 700 }}>
            {profile.displayName}
          </Typography>
          {profile.isVerified && <Chip icon={<VerifiedOutlined />} label="Верифікований кухар" color="primary" variant="outlined" size="small" />}
          <Box sx={{ ml: { sm: 'auto' } }}>
            {profile.isMe ? (
              <Button variant="outlined" startIcon={<EditOutlined />} component={RouterLink} to="/settings">
                Редагувати профіль
              </Button>
            ) : (
              <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                <FollowButton userId={profile.id} isFollowing={profile.isFollowedByMe} />
                <ReportActions type="User" id={profile.id} isOwn={profile.isMe} />
              </Stack>
            )}
          </Box>
        </Stack>

        <Stack direction="row" spacing={1.5} useFlexGap sx={{ color: 'text.secondary', flexWrap: 'wrap', alignItems: 'center' }}>
          <Typography>@{profile.userName}</Typography>
          {profile.city && (
            <Stack direction="row" spacing={0.25} sx={{ alignItems: 'center' }}>
              <PlaceOutlined fontSize="small" />
              <Typography>{profile.city}</Typography>
            </Stack>
          )}
          <Typography>На сайті з {joined}</Typography>
        </Stack>

        {profile.chef && (
          <Stack spacing={1}>
            {profile.chef.specializations.length > 0 && (
              <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {profile.chef.specializations.map((s) => (
                  <Chip key={s} size="small" variant="outlined" clickable component={RouterLink} to={`/chefs?specialization=${s}`} label={SPECIALIZATION_LABELS[s]} />
                ))}
              </Stack>
            )}
            {(profile.chef.workplace || profile.chef.experience) && (
              <Stack direction="row" spacing={0.75} sx={{ alignItems: 'flex-start' }}>
                <RestaurantOutlined fontSize="small" sx={{ mt: 0.25 }} />
                <Typography sx={{ overflowWrap: 'anywhere' }}>{[profile.chef.workplace, profile.chef.experience].filter(Boolean).join(' · ')}</Typography>
              </Stack>
            )}
          </Stack>
        )}

        {profile.bio && <Typography sx={{ whiteSpace: 'pre-line', maxWidth: 720 }}>{profile.bio}</Typography>}

        <Stack direction="row" spacing={3} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
          {counts.map((c) => (
            <Box
              key={c.tab}
              component="button"
              type="button"
              onClick={() => onOpenTab(c.tab)}
              sx={{ all: 'unset', cursor: 'pointer', '&:hover span:last-of-type': { textDecoration: 'underline' }, '&:focus-visible': { outline: 2, outlineColor: 'primary.main' } }}
            >
              <Typography component="span" sx={{ fontWeight: 700, mr: 0.5 }}>
                {c.value}
              </Typography>
              <Typography component="span" color="textSecondary">
                {c.label}
              </Typography>
            </Box>
          ))}
          <SocialLinks links={profile.socialLinks} />
        </Stack>
      </Stack>
    </Stack>
  )
}

function ProfileRecipes({ profile }: { profile: PublicProfileDto }) {
  const [page, setPage] = useState(1)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['users', profile.userName, 'recipes', page],
    queryFn: () => usersApi.recipes(profile.userName, page, RECIPES_PAGE_SIZE),
    placeholderData: keepPreviousData,
  })

  if (isPending) return <CircularProgress aria-label="Завантаження рецептів" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  if (data.items.length === 0) {
    return (
      <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
        <Typography color="textSecondary">{profile.isMe ? 'Ви ще не опублікували жодного рецепта.' : 'Опублікованих рецептів поки немає.'}</Typography>
        {profile.isMe && (
          <Button variant="outlined" component={RouterLink} to="/recipes/new">
            Створити рецепт
          </Button>
        )}
      </Stack>
    )
  }

  const pages = Math.ceil(data.totalCount / RECIPES_PAGE_SIZE)
  return (
    <Box sx={{ opacity: isFetching ? 0.6 : 1 }}>
      <Grid container spacing={2}>
        {data.items.map((recipe) => (
          <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
            <RecipeCard recipe={recipe} showAuthor={false} />
          </Grid>
        ))}
      </Grid>
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
          <Pagination count={pages} page={page} onChange={(_, p) => setPage(p)} />
        </Box>
      )}
    </Box>
  )
}
