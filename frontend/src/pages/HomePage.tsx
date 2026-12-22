import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { feedApi } from '../api/feed'
import { getErrorMessage } from '../api/problem'
import { HeaderSearch } from '../app/layout/HeaderSearch'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { leftoversUrl } from '../features/assistant/leftoversUrl'
import { IngredientAutocomplete } from '../features/dictionaries/IngredientAutocomplete'
import { useAuth } from '../features/auth/useAuth'
import { TopAuthors } from '../features/home/TopAuthors'
import { RelatedRecipes } from '../features/recipes/page/RelatedRecipes'

/**
 * Головна. Порожні блоки не показуються. Поле «Що є в холодильнику?» веде на пошук
 * за залишками з першим продуктом; сети меню й блоги — етап 8.
 */
export default function HomePage() {
  const { user, status } = useAuth()
  const navigate = useNavigate()
  useDocumentTitle(undefined)

  const { data, isPending, isError, error } = useQuery({
    queryKey: ['home', user?.id ?? null],
    queryFn: feedApi.home,
    enabled: status !== 'loading', // поки сесія відновлюється, не вантажимо головну двічі
  })

  const isEmpty = data && data.newRecipes.length === 0

  return (
    <Stack spacing={5}>
      <Stack spacing={2} sx={{ alignItems: 'center', textAlign: 'center', py: { xs: 3, md: 6 } }}>
        <Typography variant="h3" component="h1" sx={{ fontSize: { xs: '1.9rem', md: '2.6rem' }, fontWeight: 700 }}>
          Що готуємо сьогодні?
        </Typography>
        <Typography color="textSecondary" sx={{ maxWidth: 560 }}>
          Рецепти від людей, які справді їх готують: з порадами авторів і фото тих, хто вже спробував.
        </Typography>
        <Stack spacing={1.5} sx={{ width: '100%', maxWidth: 560 }}>
          <HeaderSearch />
          <IngredientAutocomplete
            label="Що є в холодильнику?"
            size="small"
            allowSuggest={false}
            value={null}
            onChange={(ingredient) => {
              if (ingredient) navigate(leftoversUrl([ingredient.id]))
            }}
          />
        </Stack>
      </Stack>

      {isPending && (
        <Box sx={{ display: 'grid', placeItems: 'center', py: 4 }}>
          <CircularProgress aria-label="Завантаження головної" />
        </Box>
      )}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {isEmpty && (
        <Stack spacing={2} sx={{ alignItems: 'center' }}>
          <Typography color="textSecondary">Рецептів ще немає. Станьте першим автором.</Typography>
          <Button variant="contained" component={RouterLink} to="/recipes/new">
            Додати рецепт
          </Button>
        </Stack>
      )}

      {data && (
        <>
          <RelatedRecipes title="Нове від ваших підписок" recipes={data.fromFollowing ?? []} more={{ to: '/feed', label: 'Уся стрічка' }} />
          <RelatedRecipes
            title="Популярне за тиждень"
            recipes={data.popularThisWeek}
            more={user ? { to: '/feed?tab=popular', label: 'Усе популярне' } : undefined}
          />
          <RelatedRecipes title="Фірмові рецепти" recipes={data.signature} more={{ to: '/recipes?signatureOnly=true', label: 'Усі фірмові' }} />
          <RelatedRecipes
            title={data.newRecipesFromChefs ? 'Нове від кухарів' : 'Нові рецепти'}
            recipes={data.newRecipes}
            more={{ to: data.newRecipesFromChefs ? '/recipes?verifiedOnly=true' : '/recipes', label: 'Усі рецепти' }}
          />
          <TopAuthors authors={data.topAuthors} />
        </>
      )}
    </Stack>
  )
}
