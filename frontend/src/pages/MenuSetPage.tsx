import { useState } from 'react'
import EditOutlined from '@mui/icons-material/EditOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useParams } from 'react-router-dom'
import { menusApi } from '../api/menus'
import { getErrorMessage, getProblem } from '../api/problem'
import type { MenuSetDto } from '../api/types'
import { LoadError } from '../components/LoadError'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ShareButton } from '../components/ShareButton'
import { CommentsSection } from '../features/comments/CommentsSection'
import { LikeToggle } from '../features/likes/LikeToggle'
import { GuestsPanel } from '../features/menus/GuestsPanel'
import { MenuDish } from '../features/menus/MenuDish'
import { days, dishes, formatCookingTime, sectionTitle } from '../features/menus/menuLabels'
import { SaveMenuButton } from '../features/menus/SaveMenuButton'
import { HiddenNotice } from '../features/moderation/HiddenNotice'
import { ReportActions } from '../features/moderation/ReportActions'
import { FollowButton } from '../features/users/FollowButton'
import { UserAvatar, UserName } from '../features/users/UserLabel'
import { useDebouncedValue } from '../hooks/useDebouncedValue'
import { plural } from '../lib/plural'

/** /menus/:slug — секції або дні з рецептами, загальний час, масштабування на N гостей, список покупок. */
export default function MenuSetPage() {
  const { slug = '' } = useParams()
  const { data: menu, isPending, isError, error, refetch } = useQuery({
    queryKey: ['menus', 'detail', slug],
    queryFn: () => menusApi.getBySlug(slug),
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })
  useDocumentTitle(menu?.title ?? (isError ? 'Сет меню не знайдено' : undefined))

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження сету меню" />
      </Box>
    )
  }
  if (isError) {
    return (
      <LoadError
        error={error}
        notFoundTitle="Сет меню не знайдено"
        notFoundText="Можливо, його видалили або ще не опублікували."
        back={{ to: '/menus', label: 'До сетів меню' }}
        onRetry={() => void refetch()}
      />
    )
  }
  return <MenuContent key={menu.id} menu={menu} />
}

function MenuContent({ menu }: { menu: MenuSetDto }) {
  const queryClient = useQueryClient()
  const [guests, setGuests] = useState(4)
  const debouncedGuests = useDebouncedValue(guests, 300)
  const scaled = useQuery({
    queryKey: ['menus', menu.id, 'scale', debouncedGuests],
    queryFn: ({ signal }) => menusApi.scale(menu.id, debouncedGuests, signal),
    placeholderData: keepPreviousData,
  })
  const ingredients = new Map(scaled.data?.recipes.map((r) => [r.recipeId, r.ingredients]))
  const stale = guests !== debouncedGuests || scaled.isFetching

  const published = menu.status === 'Published'
  const dishesCount = menu.sections.reduce((sum, s) => sum + s.recipes.length, 0)
  const time = formatCookingTime(menu.time)

  return (
    <Stack spacing={4} component="article">
      {menu.status === 'Hidden' && <HiddenNotice type="MenuSet" id={menu.id} isOwner={menu.isOwner} />}
      {menu.status === 'Draft' && <Alert severity="info">Це чернетка — її бачите лише ви. Опублікуйте сет у конструкторі, щоб його побачили інші.</Alert>}
      {menu.isOwner && menu.unavailableCount > 0 && (
        <Alert severity="warning">
          {menu.unavailableCount} {plural(menu.unavailableCount, ['страву', 'страви', 'страв'])} не показано: рецепт видалили або приховали. Замініть у конструкторі.
        </Alert>
      )}

      <Grid container spacing={4}>
        {menu.cover && (
          <Grid size={{ xs: 12, md: 6 }}>
            <Box component="img" src={menu.cover.url} alt="" sx={{ display: 'block', width: '100%', aspectRatio: '4 / 3', objectFit: 'cover', borderRadius: 1 }} />
          </Grid>
        )}
        <Grid size={{ xs: 12, md: menu.cover ? 6 : 12 }}>
          <Stack spacing={2}>
            {menu.tags.length > 0 && (
              <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {menu.tags.map((tag) => (
                  <Chip key={tag.slug} size="small" variant="outlined" label={`#${tag.name}`} clickable component={RouterLink} to={`/menus?tag=${tag.slug}`} />
                ))}
              </Stack>
            )}
            <Typography variant="h3" component="h1" sx={{ fontSize: { xs: '2rem', md: '2.6rem' }, fontWeight: 700, overflowWrap: 'anywhere' }}>
              {menu.title}
            </Typography>
            <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
              <UserAvatar user={menu.author} />
              <UserName user={menu.author} />
              {!menu.isOwner && <FollowButton userId={menu.author.id} isFollowing={menu.isAuthorFollowedByMe} size="small" />}
            </Stack>
            <div>
              <Typography sx={{ fontWeight: 600 }}>
                {[menu.layout === 'Days' && days(menu.sections.length), dishes(dishesCount), time].filter(Boolean).join(' · ')}
              </Typography>
              {time && (
                <Typography variant="body2" color="textSecondary">
                  Загальний час — сума часу всіх страв{menu.time.isPartial ? '; у частини рецептів час не вказано' : ''}
                </Typography>
              )}
            </div>
            {menu.description && <Typography sx={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}>{menu.description}</Typography>}
            <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', displayPrint: 'none' }}>
              {published && (
                <>
                  <LikeToggle
                    isLiked={menu.isLikedByMe}
                    likesCount={menu.likesCount}
                    request={(like) => (like ? menusApi.like(menu.id) : menusApi.unlike(menu.id))}
                    onChanged={(result) => {
                      queryClient.setQueryData<MenuSetDto>(['menus', 'detail', menu.slug], (old) =>
                        old ? { ...old, isLikedByMe: result.isLiked, likesCount: result.likesCount } : old,
                      )
                      void queryClient.invalidateQueries({ queryKey: ['menus', 'list'], refetchType: 'none' })
                    }}
                  />
                  <SaveMenuButton menu={menu} />
                  <ShareButton title={menu.title} />
                  <ReportActions type="MenuSet" id={menu.id} isOwn={menu.isOwner} onModerated={() => void queryClient.invalidateQueries({ queryKey: ['menus'] })} />
                </>
              )}
              {menu.isOwner && (
                <Button variant="outlined" startIcon={<EditOutlined />} component={RouterLink} to={`/menus/${menu.id}/edit`}>
                  Редагувати
                </Button>
              )}
            </Stack>
          </Stack>
        </Grid>
      </Grid>

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, md: 4 }} sx={{ order: { md: 2 } }}>
          <GuestsPanel menuId={menu.id} guests={guests} onChange={setGuests} canShop={published && dishesCount > 0} />
        </Grid>
        <Grid size={{ xs: 12, md: 8 }}>
          <Stack spacing={4}>
            {scaled.isError && <Alert severity="error">{getErrorMessage(scaled.error)}</Alert>}
            {menu.sections.map((section, index) => (
              <Box key={section.id} component="section">
                <Stack direction="row" useFlexGap sx={{ alignItems: 'baseline', justifyContent: 'space-between', flexWrap: 'wrap', columnGap: 2, mb: 1.5 }}>
                  <Typography variant="h5" component="h2" sx={{ overflowWrap: 'anywhere' }}>
                    {sectionTitle(menu.layout, section.title, index)}
                  </Typography>
                  {section.time.minutes !== null && (
                    <Typography variant="body2" color="textSecondary">
                      {formatCookingTime(section.time)}
                    </Typography>
                  )}
                </Stack>
                <Stack spacing={2}>
                  {section.recipes.map((recipe) => (
                    <MenuDish key={recipe.id} recipe={recipe} ingredients={ingredients.get(recipe.id)} guests={guests} stale={stale} />
                  ))}
                  {section.recipes.length === 0 && <Typography color="textSecondary">Рецептів тут поки немає.</Typography>}
                </Stack>
              </Box>
            ))}
            {menu.sections.length === 0 && <Typography color="textSecondary">Сет ще порожній.</Typography>}
          </Stack>
        </Grid>
      </Grid>

      {published && <CommentsSection target={{ menuSetId: menu.id }} />}
    </Stack>
  )
}
