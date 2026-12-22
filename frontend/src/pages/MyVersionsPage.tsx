import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { adaptationsApi } from '../api/adaptations'
import { getErrorMessage } from '../api/problem'
import type { AdaptationSummaryDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { adaptationKeys } from '../features/adaptations/adaptationKeys'
import { forServings } from '../features/assistant/assistantLabels'
import { formatDate } from '../lib/date'
import { plural } from '../lib/plural'

/** /my-versions — збережені адаптації, новіші першими. Приватні. */
export default function MyVersionsPage() {
  useDocumentTitle('Мої версії рецептів')
  const { data, isPending, isError, error } = useQuery({ queryKey: adaptationKeys.mine(), queryFn: () => adaptationsApi.mine() })

  return (
    <Stack spacing={3}>
      <div>
        <Typography variant="h4" component="h1">
          Мої версії рецептів
        </Typography>
        <Typography color="textSecondary">Рецепти, які ви підлаштували під себе. Їх бачите лише ви.</Typography>
      </div>

      {isPending && <CircularProgress aria-label="Завантаження версій" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data?.length === 0 && (
        <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
          <Typography>Поки порожньо. Відкрийте рецепт, натисніть «Адаптувати з Culinary Assistant» і збережіть заміну, яка вам підходить.</Typography>
          <Button variant="outlined" component={RouterLink} to="/recipes">
            До каталогу
          </Button>
        </Stack>
      )}
      {data && data.length > 0 && (
        <Stack spacing={1.5}>
          {data.map((v) => (
            <VersionRow key={v.id} version={v} />
          ))}
        </Stack>
      )}
    </Stack>
  )
}

function VersionRow({ version: v }: { version: AdaptationSummaryDto }) {
  const facts = [
    v.replacementsCount > 0 && `${v.replacementsCount} ${plural(v.replacementsCount, ['заміна', 'заміни', 'замін'])}`,
    forServings(v.servings),
    formatDate(v.createdAt),
  ].filter(Boolean)

  return (
    <Card>
      <CardActionArea component={RouterLink} to={`/my-versions/${v.id}`} sx={{ display: 'flex', justifyContent: 'flex-start', alignItems: 'stretch' }}>
        <Box sx={{ width: { xs: 96, sm: 140 }, flexShrink: 0, bgcolor: 'action.hover', display: 'grid', placeItems: 'center' }}>
          {v.recipe?.cover ? (
            <Box component="img" src={v.recipe.cover.url} alt="" loading="lazy" sx={{ display: 'block', width: '100%', height: '100%', objectFit: 'cover' }} />
          ) : (
            <RestaurantOutlined sx={{ fontSize: 36, color: 'text.disabled' }} aria-hidden />
          )}
        </Box>
        <Stack spacing={0.5} sx={{ p: 2, minWidth: 0 }}>
          <Typography variant="h6" component="h2" sx={{ overflowWrap: 'anywhere' }}>
            {v.recipe ? v.recipe.title : 'Рецепт недоступний'}
          </Typography>
          <Typography sx={{ overflowWrap: 'anywhere' }}>Моя версія: {v.title}</Typography>
          <Typography variant="body2" color="textSecondary">
            {v.recipe && `Автор: ${v.recipe.author.displayName} · `}
            {facts.join(' · ')}
          </Typography>
          {v.isOutdated && <Chip size="small" color="warning" variant="outlined" label="Оригінальний рецепт змінено" sx={{ alignSelf: 'flex-start' }} />}
        </Stack>
      </CardActionArea>
    </Card>
  )
}
