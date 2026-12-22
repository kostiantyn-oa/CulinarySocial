import { useState } from 'react'
import ArrowForwardOutlined from '@mui/icons-material/ArrowForwardOutlined'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import BookmarkAddOutlined from '@mui/icons-material/BookmarkAddOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Divider from '@mui/material/Divider'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { assistantApi } from '../../api/assistant'
import { meApi } from '../../api/me'
import type { AdaptationDiet, RecipeDetailDto } from '../../api/types'
import { AssistantAnswer } from './AssistantAnswer'
import { AssistantError } from './AssistantError'
import { ReplacementView } from './ReplacementView'
import { DIET_OPTIONS, dietTitle, forServings } from './assistantLabels'
import type { DraftReplacement, VersionDraft } from '../adaptations/versionDraft'
import { toDraftReplacement } from '../adaptations/versionDraft'
import { useDictionary } from '../dictionaries/useDictionaries'
import { useAssistantRequest } from './useAssistantRequest'

interface DietTabProps {
  recipe: RecipeDetailDto
  initialDiet: AdaptationDiet | null
  onSave: (draft: VersionDraft) => void
}

/** Адаптація під дієту: що саме не підходить, визначає код за довідником, ШІ пропонує лише заміни. */
export function DietTab({ recipe, initialDiet, onSave }: DietTabProps) {
  const [diet, setDiet] = useState<AdaptationDiet | null>(initialDiet)
  const request = useAssistantRequest(assistantApi.dietAdapt)
  const result = request.data
  const { data: profile } = useQuery({ queryKey: ['me', 'diet-profile'], queryFn: meApi.dietProfile, staleTime: 5 * 60_000 })
  const hasProfile = Boolean(profile && (profile.allergenIds.length > 0 || profile.diets.length > 0))
  const { data: allergens = [] } = useDictionary('allergens')

  const saveable = (result?.items ?? [])
    .map((i) => i.replacement && toDraftReplacement(i.recipeIngredientId, i.originalName, i.replacement))
    .filter((r): r is DraftReplacement => Boolean(r))
  const save = () => {
    if (!result) return
    // «За моїм профілем» → «без глютену, без молока»: лише те, що справді було в замінених інгредієнтах
    const replacedIds = new Set(result.items.map((i) => i.recipeIngredientId))
    const present = new Set(recipe.ingredientGroups.flatMap((g) => g.ingredients).filter((i) => replacedIds.has(i.id)).flatMap((i) => i.allergenSlugs))
    const mine = allergens.filter((a) => profile?.allergenIds.includes(a.id) && present.has(a.slug)).map((a) => a.slug)
    onSave({
      title: dietTitle(result.diet, mine, profile?.diets ?? []),
      baseServings: result.servings,
      servings: null,
      notes: result.notes,
      replacements: saveable,
    })
  }
  const options = DIET_OPTIONS.filter((o) => o.value !== 'MyProfile' || hasProfile)

  return (
    <Stack spacing={2.5}>
      <Stack spacing={1}>
        <Typography variant="body2">Якою має стати страва</Typography>
        <Stack direction="row" spacing={1} useFlexGap role="group" aria-label="Дієта" sx={{ flexWrap: 'wrap' }}>
          {options.map((o) => (
            <Chip
              key={o.value}
              label={o.label}
              color={diet === o.value ? 'primary' : 'default'}
              variant={diet === o.value ? 'filled' : 'outlined'}
              aria-pressed={diet === o.value}
              onClick={() => {
                setDiet(o.value)
                request.reset()
              }}
            />
          ))}
        </Stack>
        {profile && !hasProfile && (
          <Typography variant="caption" color="textSecondary">
            Вкажіть алергени й дієти в{' '}
            <Link component={RouterLink} to="/settings?tab=diet">
              харчовому профілі
            </Link>{' '}
            — і помічник враховуватиме їх щоразу.
          </Typography>
        )}
      </Stack>

      <Button
        variant="contained"
        startIcon={<AutoAwesomeOutlined />}
        loading={request.isPending}
        loadingPosition="start"
        disabled={!diet}
        onClick={() => diet && request.mutate({ recipeId: recipe.id, diet })}
      >
        {request.isPending ? 'Адаптуємо…' : 'Адаптувати рецепт'}
      </Button>

      {request.isError && <AssistantError error={request.error} />}

      {result?.alreadySuitable && <Alert severity="success">Рецепт уже підходить — нічого замінювати не треба.</Alert>}

      {result?.meta && (
        <AssistantAnswer meta={result.meta} showDisclaimer>
          <Typography variant="body2" color="textSecondary">
            Що замінити, {forServings(result.servings)}:
          </Typography>
          <Stack spacing={2} divider={<Divider />}>
            {result.items.map((item) => (
              <Box key={item.recipeIngredientId}>
                <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center', color: 'text.secondary', mb: 0.5 }}>
                  <Typography variant="body2" component="s">
                    {item.originalName}
                  </Typography>
                  <ArrowForwardOutlined sx={{ fontSize: 16 }} aria-hidden />
                </Stack>
                {item.replacement ? (
                  <ReplacementView replacement={item.replacement} />
                ) : (
                  <Alert severity="warning" sx={{ py: 0 }}>
                    Безпечної заміни не знайшлося. Спробуйте обійтися без цього інгредієнта.
                  </Alert>
                )}
              </Box>
            ))}
          </Stack>
          {result.notes && <Typography variant="body2">{result.notes}</Typography>}
          {saveable.length > 0 && (
            <Stack spacing={0.5}>
              <Button variant="outlined" startIcon={<BookmarkAddOutlined />} onClick={save}>
                Зберегти у мою версію
              </Button>
              {saveable.length < result.items.length && (
                <Typography variant="caption" color="textSecondary">
                  Збережуться лише заміни з довідника: {saveable.length} із {result.items.length}.
                </Typography>
              )}
            </Stack>
          )}
        </AssistantAnswer>
      )}
    </Stack>
  )
}
