import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useParams } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { recipesApi } from '../api/recipes'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { CommentsSection } from '../features/comments/CommentsSection'
import { DietProfileBanner } from '../features/recipes/page/DietProfileBanner'
import { IngredientsPanel } from '../features/recipes/page/IngredientsPanel'
import { RecipeGallery } from '../features/recipes/page/RecipeGallery'
import { RecipeHeader } from '../features/recipes/page/RecipeHeader'
import { RelatedRecipes } from '../features/recipes/page/RelatedRecipes'
import { RichTextBlock } from '../features/recipes/page/RichTextBlock'
import { StepsList } from '../features/recipes/page/StepsList'
import { VideoEmbed } from '../features/recipes/page/VideoEmbed'
import { ReviewsSection } from '../features/reviews/ReviewsSection'

/**
 * Сторінка рецепта. Збереження в колекцію й список покупок — етап 6,
 * Culinary Assistant — етап 7, «Входить у сети меню» — етап 8, режим готування — етап 11.
 */
export default function RecipePage() {
  const { slug = '' } = useParams()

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

  const authorRecipes = (moreFromAuthor.data?.items ?? []).filter((r) => r.id !== recipe.id).slice(0, 4)
  const similarRecipes = (similar.data ?? []).filter((r) => !authorRecipes.some((a) => a.id === r.id))

  return (
    <Stack spacing={5} component="article">
      {recipe.status !== 'Published' && (
        <Alert severity={recipe.status === 'Hidden' ? 'warning' : 'info'} sx={{ displayPrint: 'none' }}>
          {recipe.status === 'Hidden'
            ? 'Рецепт приховано модератором: його бачите лише ви та модератори.'
            : 'Це чернетка — її бачите лише ви. Опублікуйте рецепт у редакторі, щоб його побачили інші.'}
        </Alert>
      )}

      <DietProfileBanner recipe={recipe} />

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, md: 6 }}>
          <RecipeGallery key={recipe.id} cover={recipe.cover} gallery={recipe.gallery} title={recipe.title} />
        </Grid>
        <Grid size={{ xs: 12, md: 6 }}>
          <RecipeHeader recipe={recipe} />
        </Grid>
      </Grid>

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, md: 5, lg: 4 }}>
          <IngredientsPanel key={recipe.id} recipe={recipe} />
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
    </Stack>
  )
}
