import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation, useNavigate, useParams } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { recipesApi } from '../api/recipes'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { AssistantPanel } from '../features/assistant/AssistantPanel'
import type { AssistantTarget, OpenAssistant } from '../features/assistant/assistantState'
import { useAuth } from '../features/auth/useAuth'
import { CommentsSection } from '../features/comments/CommentsSection'
import { DietProfileBanner } from '../features/recipes/page/DietProfileBanner'
import { IngredientsPanel } from '../features/recipes/page/IngredientsPanel'
import { RecipeGallery } from '../features/recipes/page/RecipeGallery'
import { RecipeHeader } from '../features/recipes/page/RecipeHeader'
import { MenusWithRecipe } from '../features/menus/MenuLists'
import { HiddenNotice } from '../features/moderation/HiddenNotice'
import { useRegisterView } from '../features/recipes/page/useRegisterView'
import { RelatedRecipes } from '../features/recipes/page/RelatedRecipes'
import { RichTextBlock } from '../features/recipes/page/RichTextBlock'
import { StepsList } from '../features/recipes/page/StepsList'
import { VideoEmbed } from '../features/recipes/page/VideoEmbed'
import { ReviewsSection } from '../features/reviews/ReviewsSection'

/**
 * Сторінка рецепта з панеллю Culinary Assistant. «Входить у сети меню» — етап 8, режим готування — етап 11.
 */
export default function RecipePage() {
  const { slug = '' } = useParams()
  const queryClient = useQueryClient()
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  // key: кожне відкриття з іншим вибором (наприклад, іконка біля інгредієнта) починає панель заново
  const [assistant, setAssistant] = useState<{ recipeSlug: string; target: AssistantTarget; key: number; open: boolean } | null>(null)

  const { data: recipe, isPending, isError, error } = useQuery({
    queryKey: ['recipes', 'detail', slug],
    queryFn: () => recipesApi.getBySlug(slug),
    retry: (count, e) => getProblem(e)?.status !== 404 && count < 1,
  })

  const similar = useQuery({
    queryKey: ['recipes', recipe?.id, 'similar'],
    queryFn: () => recipesApi.similar(recipe!.id, 4),
    enabled: recipe?.status === 'Published',
    staleTime: 5 * 60_000,
  })

  const moreFromAuthor = useQuery({
    queryKey: ['recipes', 'catalog', { author: recipe?.author.userName, pageSize: 5 }],
    queryFn: () => recipesApi.catalog({ author: recipe!.author.userName, pageSize: 5 }),
    enabled: Boolean(recipe),
    staleTime: 5 * 60_000,
  })

  useRegisterView(recipe)
  useDocumentTitle(recipe?.title ?? (isError ? 'Рецепт не знайдено' : undefined))

  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 8 }}>
        <CircularProgress aria-label="Завантаження рецепта" />
      </Box>
    )
  }

  if (isError) {
    const notFound = getProblem(error)?.status === 404
    return (
      <Alert
        severity={notFound ? 'info' : 'error'}
        action={
          <Button component={RouterLink} to="/recipes">
            До каталогу
          </Button>
        }
      >
        {notFound ? 'Рецепт не знайдено. Можливо, його видалили або ще не опублікували.' : getErrorMessage(error)}
      </Alert>
    )
  }

  const openAssistant: OpenAssistant = (target) => {
    if (!user) {
      navigate(`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`)
      return
    }
    setAssistant((prev) => {
      const isSame = prev?.recipeSlug === slug && JSON.stringify(prev.target) === JSON.stringify(target)
      return { recipeSlug: slug, target, key: isSame ? prev.key : (prev?.key ?? 0) + 1, open: true }
    })
  }
  const isPublished = recipe.status === 'Published'

  const authorRecipes = (moreFromAuthor.data?.items ?? []).filter((r) => r.id !== recipe.id).slice(0, 4)
  const similarRecipes = (similar.data ?? []).filter((r) => !authorRecipes.some((a) => a.id === r.id))

  return (
    <Stack spacing={5} component="article">
      {recipe.status === 'Hidden' && <HiddenNotice type="Recipe" id={recipe.id} isOwner={recipe.isOwner} />}
      {recipe.status === 'Draft' && (
        <Alert severity="info" sx={{ displayPrint: 'none' }}>
          Це чернетка — її бачите лише ви. Опублікуйте рецепт у редакторі, щоб його побачили інші.
        </Alert>
      )}

      <DietProfileBanner recipe={recipe} onAdapt={isPublished ? () => openAssistant({ tab: 'diet', diet: 'MyProfile' }) : undefined} />

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, md: 6 }}>
          <RecipeGallery key={recipe.id} cover={recipe.cover} gallery={recipe.gallery} title={recipe.title} />
        </Grid>
        <Grid size={{ xs: 12, md: 6 }}>
          <RecipeHeader recipe={recipe} onOpenAssistant={() => openAssistant({ tab: 'substitute' })} onModerated={() => void queryClient.invalidateQueries({ queryKey: ['recipes'] })} />
        </Grid>
      </Grid>

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, md: 5, lg: 4 }}>
          <IngredientsPanel key={recipe.id} recipe={recipe} onOpenAssistant={isPublished ? openAssistant : undefined} />
        </Grid>
        <Grid size={{ xs: 12, md: 7, lg: 8 }}>
          <Stack spacing={5}>
            <StepsList steps={recipe.steps} />
            {recipe.youTubeVideoId && <VideoEmbed videoId={recipe.youTubeVideoId} title={recipe.title} />}
            {recipe.tipsHtml && <RichTextBlock title="Авторські фішки та поради" html={recipe.tipsHtml} />}
            {recipe.storyHtml && <RichTextBlock title="Історія рецепта" html={recipe.storyHtml} />}
            {recipe.tags.length > 0 && (
              <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {recipe.tags.map((tag) => (
                  <Chip key={tag.id} label={`#${tag.name}`} clickable component={RouterLink} to={`/recipes?tag=${tag.slug}`} variant="outlined" />
                ))}
              </Stack>
            )}
          </Stack>
        </Grid>
      </Grid>

      {recipe.status === 'Published' && <ReviewsSection key={recipe.id} recipe={recipe} />}
      {recipe.status === 'Published' && <CommentsSection key={`c-${recipe.id}`} target={{ recipeId: recipe.id }} />}

      <RelatedRecipes title={`Більше від ${recipe.author.displayName}`} recipes={authorRecipes} showAuthor={false} />
      <RelatedRecipes title="Схожі рецепти" recipes={similarRecipes} />
      {isPublished && <MenusWithRecipe recipeId={recipe.id} />}

      {user && assistant?.recipeSlug === slug && (
        <AssistantPanel
          key={assistant.key}
          recipe={recipe}
          target={assistant.target}
          open={assistant.open}
          onClose={() => setAssistant((prev) => prev && { ...prev, open: false })}
        />
      )}
    </Stack>
  )
}
