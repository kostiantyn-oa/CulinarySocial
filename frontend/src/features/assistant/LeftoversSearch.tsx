import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import FormControlLabel from '@mui/material/FormControlLabel'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Switch from '@mui/material/Switch'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { getErrorMessage } from '../../api/problem'
import { searchApi } from '../../api/search'
import type { LeftoversRecipeDto } from '../../api/types'
import { IngredientAutocomplete } from '../dictionaries/IngredientAutocomplete'
import { RecipeCard } from '../recipes/RecipeCard'
import { useIngredientNames } from '../recipes/catalog/useIngredientNames'
import { useAuth } from '../auth/useAuth'
import { TextProducts } from './TextProducts'
import { MAX_LEFTOVERS, keepOtherTab, leftoversParams } from './leftoversUrl'

/** Пошук за залишками: алгоритм на бекенді, без ШІ — тому працює і для гостей, і коли ліміт ШІ вичерпано. */
export function LeftoversSearch() {
  const [searchParams, setSearchParams] = useSearchParams()
  const { user } = useAuth()
  const ids = [...new Set(searchParams.getAll('have'))]
  const hasBasics = searchParams.get('basics') !== 'no'
  const ingredientName = useIngredientNames(ids)

  const update = (nextIds: string[], nextBasics = hasBasics) => 
    setSearchParams(keepOtherTab(leftoversParams(nextIds, nextBasics), searchParams, 'leftovers'), { replace: true })

  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['leftovers', [...ids].sort(), hasBasics],
    queryFn: ({ signal }) => searchApi.leftovers(ids, hasBasics, signal),
    enabled: ids.length > 0,
    placeholderData: keepPreviousData,
  })

  const full = ids.length >= MAX_LEFTOVERS
  const nothing = data && data.haveAll.length === 0 && data.missingFew.length === 0

  return (
    <Stack spacing={3}>
      <Stack spacing={1.5} sx={{ maxWidth: 640 }}>
        <Typography color="textSecondary">
          Додайте продукти, які є вдома, — покажемо рецепти, для яких вистачає основних інгредієнтів або бракує лише одного чи двох.
        </Typography>
        {full ? (
          <Alert severity="info">Можна додати до {MAX_LEFTOVERS} продуктів.</Alert>
        ) : (
          <IngredientAutocomplete
            label="Додати продукт"
            allowSuggest={false}
            value={null}
            onChange={(ingredient) => {
              if (ingredient && !ids.includes(ingredient.id)) update([...ids, ingredient.id])
            }}
          />
        )}
        {user && !full && <TextProducts onAdd={(added) => update([...new Set([...ids, ...added])].slice(0, MAX_LEFTOVERS))} />}
        {ids.length > 0 && (
          <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
            {ids.map((id) => (
              <Chip key={id} label={ingredientName(id)} onDelete={() => update(ids.filter((x) => x !== id))} />
            ))}
            {ids.length > 1 && (
              <Button size="small" onClick={() => update([])}>
                Очистити
              </Button>
            )}
          </Stack>
        )}
        <FormControlLabel
          control={<Switch checked={hasBasics} onChange={(e) => update(ids, e.target.checked)} />}
          label="У мене є базові продукти: сіль, перець, олія, вода, цукор"
        />
      </Stack>

      {ids.length > 0 && isPending && <CircularProgress aria-label="Пошук рецептів" />}
      {ids.length > 0 && isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {ids.length > 0 && data && (
        <Stack spacing={4} sx={{ opacity: isFetching ? 0.6 : 1 }} aria-live="polite">
          <LeftoversGroup title="Є все основне" items={data.haveAll} />
          <LeftoversGroup title="Не вистачає 1–2 інгредієнтів" items={data.missingFew} />
          {nothing && (
            <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
              <Typography color="textSecondary">Рецептів із такими продуктами поки немає. Додайте ще щось або перегляньте каталог.</Typography>
              <Button variant="outlined" component={RouterLink} to="/recipes">
                До каталогу
              </Button>
            </Stack>
          )}
        </Stack>
      )}
    </Stack>
  )
}

function LeftoversGroup({ title, items }: { title: string; items: LeftoversRecipeDto[] }) {
  if (items.length === 0) return null
  return (
    <Box component="section">
      <Typography variant="h5" component="h2" sx={{ mb: 1.5 }}>
        {title}
      </Typography>
      <Grid container spacing={2}>
        {items.map(({ recipe, matchedCount, requiredCount, missing }) => (
          <Grid key={recipe.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
            <RecipeCard
              recipe={recipe}
              badge={
                <Typography variant="body2" color={missing.length > 0 ? 'textSecondary' : 'success'}>
                  {missing.length > 0 ? `Бракує: ${missing.map((m) => m.toLowerCase()).join(', ')}` : `Є ${matchedCount} з ${requiredCount}`}
                </Typography>
              }
            />
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}
