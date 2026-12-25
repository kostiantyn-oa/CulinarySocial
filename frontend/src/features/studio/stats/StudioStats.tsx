import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Alert from '@mui/material/Alert'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { getErrorMessage } from '../../../api/problem'
import { studioApi } from '../../../api/studio'
import type { ActivityTotalsDto, DailyActivityDto, RecipeStatsRowDto, StatsDays } from '../../../api/types'
import { DailyActivity } from '../../../components/charts/DailyActivity'
import { metricDifference } from '../../../components/metricDifference'
import { MetricTiles } from '../../../components/MetricTiles'
import { PeriodToggle } from '../../../components/PeriodToggle'
import { readPeriod } from '../../../components/periods'

/** Студія → «Статистика». Період (?days=) і вибраний рецепт (?recipe=) — в URL. */
export function StudioStats() {
  const [params, setParams] = useSearchParams()
  const days = readPeriod(params.get('days'), 30)
  const recipeId = params.get('recipe')

  const setParam = (name: string, value: string | null) => {
    const next = new URLSearchParams(params)
    if (value === null) next.delete(name)
    else next.set(name, value)
    setParams(next)
  }

  return (
    <Stack spacing={3}>
      <PeriodToggle value={days} onChange={(value) => setParam('days', String(value))} />
      {recipeId ? (
        <RecipeStats id={recipeId} days={days} onBack={() => setParam('recipe', null)} />
      ) : (
        <AllStats days={days} onOpenRecipe={(id) => setParam('recipe', id)} />
      )}
    </Stack>
  )
}

function AllStats({ days, onOpenRecipe }: { days: StatsDays; onOpenRecipe: (id: string) => void }) {
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['studio', 'stats', days],
    queryFn: () => studioApi.stats(days),
    placeholderData: keepPreviousData,
  })
  if (isPending) return <CircularProgress aria-label="Завантаження статистики" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  return (
    <Stack spacing={3} sx={{ opacity: isFetching ? 0.6 : 1 }}>
      <Tiles
        current={data.current}
        previous={data.previous}
        followers={{ total: data.followersCount, current: data.newFollowers, previous: data.previousNewFollowers }}
      />
      <Activity daily={data.daily} />
      <Box component="section">
        <Typography variant="h6" component="h2" sx={{ mb: 1 }}>
          Рецепти за період
        </Typography>
        {data.recipes.length === 0 ? (
          <Typography color="textSecondary">За цей період рецепти ще ніхто не переглядав.</Typography>
        ) : (
          <RecipesTable recipes={data.recipes} onOpen={onOpenRecipe} />
        )}
      </Box>
      <Typography variant="body2" color="textSecondary">
        Один браузер — один перегляд рецепта на день; ваші власні перегляди не рахуються. Перегляди збираються з моменту появи статистики на сайті.
      </Typography>
    </Stack>
  )
}

function RecipeStats({ id, days, onBack }: { id: string; days: StatsDays; onBack: () => void }) {
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['studio', 'stats', 'recipe', id, days],
    queryFn: () => studioApi.recipeStats(id, days),
    placeholderData: keepPreviousData,
  })
  const back = (
    <Button startIcon={<ArrowBackOutlined />} onClick={onBack} sx={{ alignSelf: 'flex-start' }}>
      Усі рецепти
    </Button>
  )
  if (isPending) return <CircularProgress aria-label="Завантаження статистики" />
  if (isError) {
    return (
      <Stack spacing={2}>
        {back}
        <Alert severity="error">{getErrorMessage(error)}</Alert>
      </Stack>
    )
  }
  return (
    <Stack spacing={3} sx={{ opacity: isFetching ? 0.6 : 1 }}>
      {back}
      <Typography variant="h5" component="h2" sx={{ overflowWrap: 'anywhere' }}>
        <Link component={RouterLink} to={`/recipes/${data.slug}`} underline="hover" color="inherit">
          {data.title}
        </Link>
      </Typography>
      <Tiles current={data.current} previous={data.previous} />
      <Activity daily={data.daily} />
    </Stack>
  )
}

interface TilesProps {
  current: ActivityTotalsDto
  previous: ActivityTotalsDto
  /** Лише для загальної статистики */
  followers?: { total: number; current: number; previous: number }
}

function Tiles({ current, previous, followers }: TilesProps) {
  return (
    <MetricTiles
      metrics={[
        { label: 'Перегляди', value: current.views, notes: [metricDifference(current.views, previous.views)] },
        { label: 'Лайки', value: current.likes, notes: [metricDifference(current.likes, previous.likes)] },
        { label: 'Збереження', value: current.saves, notes: [metricDifference(current.saves, previous.saves)] },
        ...(followers
          ? [{ label: 'Нові підписники', value: followers.current, notes: [metricDifference(followers.current, followers.previous), `Усього: ${followers.total}`] }]
          : []),
      ]}
    />
  )
}

function Activity({ daily }: { daily: DailyActivityDto[] }) {
  return (
    <DailyActivity
      daily={daily}
      charts={[
        { title: 'Перегляди за днями', series: [{ key: 'views', label: 'Перегляди' }] },
        {
          title: 'Лайки й збереження за днями',
          series: [
            { key: 'likes', label: 'Лайки' },
            { key: 'saves', label: 'Збереження' },
          ],
        },
      ]}
    />
  )
}

function RecipesTable({ recipes, onOpen }: { recipes: RecipeStatsRowDto[]; onOpen: (id: string) => void }) {
  return (
    <TableContainer sx={{ border: 1, borderColor: 'divider', borderRadius: 1, '& .MuiTableCell-root': { px: { xs: 1, sm: 2 } } }}>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Рецепт</TableCell>
            <TableCell align="right">Перегляди</TableCell>
            <TableCell align="right">Лайки</TableCell>
            <TableCell align="right">Збереження</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {recipes.map((r) => (
            <TableRow key={r.id}>
              <TableCell>
                <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center' }}>
                  <Avatar variant="rounded" src={r.cover?.url} alt="" sx={{ display: { xs: 'none', sm: 'flex' } }}>
                    <RestaurantOutlined fontSize="small" />
                  </Avatar>
                  <Link component="button" type="button" underline="hover" onClick={() => onOpen(r.id)} sx={{ textAlign: 'left', overflowWrap: 'anywhere' }}>
                    {r.title}
                  </Link>
                </Stack>
              </TableCell>
              <TableCell align="right">{r.views.toLocaleString('uk-UA')}</TableCell>
              <TableCell align="right">{r.likes}</TableCell>
              <TableCell align="right">{r.saves}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
