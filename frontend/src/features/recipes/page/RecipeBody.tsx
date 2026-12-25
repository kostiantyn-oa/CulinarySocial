import { useState } from 'react'
import Chip from '@mui/material/Chip'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import { Link as RouterLink } from 'react-router-dom'
import type { RecipeDetailDto } from '../../../api/types'
import type { OpenAssistant } from '../../assistant/assistantState'
import { IngredientsPanel } from './IngredientsPanel'
import { RichTextBlock } from './RichTextBlock'
import { StepsList } from './StepsList'
import { useScaledIngredients } from './useScaledIngredients'
import { VideoEmbed } from './VideoEmbed'

interface RecipeBodyProps {
  recipe: RecipeDetailDto
  /** Немає — рецепт не опубліковано, помічник недоступний */
  onOpenAssistant?: OpenAssistant
}

/** Інгредієнти, кроки, відео, фішки й історія. Вибрані порції спільні для списку інгредієнтів і режиму готування. */
export function RecipeBody({ recipe, onOpenAssistant }: RecipeBodyProps) {
  const [servings, setServings] = useState(recipe.servings)
  const { groups, waiting } = useScaledIngredients(recipe, servings)

  return (
    <Grid container spacing={4}>
      <Grid size={{ xs: 12, md: 5, lg: 4 }}>
        <IngredientsPanel recipe={recipe} groups={groups} waiting={waiting} servings={servings} onServingsChange={setServings} onOpenAssistant={onOpenAssistant} />
      </Grid>
      <Grid size={{ xs: 12, md: 7, lg: 8 }}>
        <Stack spacing={5}>
          <StepsList title={recipe.title} steps={recipe.steps} ingredients={{ servings, groups }} />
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
  )
}
