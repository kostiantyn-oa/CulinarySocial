import { lazy, Suspense, useState } from 'react'
import ArrowBackOutlined from '@mui/icons-material/ArrowBackOutlined'
import RestaurantOutlined from '@mui/icons-material/RestaurantOutlined'
import Alert from '@mui/material/Alert'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { getErrorMessage } from '../../../api/problem'
import { studioApi } from '../../../api/studio'
import type { ActivityTotalsDto, DailyActivityDto, RecipeStatsRowDto, StatsDays } from '../../../api/types'
import { formatFullDay } from './statsFormat'

// recharts важить більше за решту Студії — вантажиться лише на цій вкладці
const StatsCharts = lazy(() => import('./StatsCharts'))

const PERIODS: { value: StatsDays; label: string }[] = [
  { value: 7, label: '7 днів' },
  { value: 30, label: '30 днів' },
  { value: 90, label: '90 днів' },
]

/** Студія → «Статистика». Період (?days=) і вибраний рецепт (?recipe=) — в URL. */
export function StudioStats() {
  const [params, setParams] = useSearchParams()
  const days = PERIODS.find((p) => String(p.value) === params.get('days'))?.value ?? 30
  const recipeId = params.get('recipe')

  const setParam = (name: string, value: string | null) => {
    const next = new URLSearchParams(params)
    if (value === null) next.delete(name)
    else next.set(name, value)
    setParams(next)
  }

  return (
    <Stack spacing={3}>
      <ToggleButtonGroup exclusive size="small" value={days} aria-label="Період" onChange={(_, value: StatsDays | null) => value && setParam('days', String(value))}>
        {PERIODS.map((p) => (
          <ToggleButton key={p.value} value={p.value} sx={{ textTransform: 'none', px: 2 }}>
            {p.label}
          </ToggleButton>
        ))}
      </ToggleButtonGroup>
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
  const tiles = [
    { label: 'Перегляди', value: current.views, before: previous.views },
    { label: 'Лайки', value: current.likes, before: previous.likes },
    { label: 'Збереження', value: current.saves, before: previous.saves },
    ...(followers ? [{ label: 'Нові підписники', value: followers.current, before: followers.previous, note: `Усього: ${followers.total}` }] : []),
  ]
  return (
    <Grid container spacing={2}>
      {tiles.map((tile) => (
        <Grid key={tile.label} size={{ xs: 6, md: followers ? 3 : 4 }}>
          <Card sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="body2" color="textSecondary">
                {tile.label}
              </Typography>
              <Typography variant="h4" component="p">
                {tile.value.toLocaleString('uk-UA')}
              </Typography>
              <Typography variant="body2" color="textSecondary">
                {difference(tile.value, tile.before)}
              </Typography>
              {'note' in tile && (
                <Typography variant="body2" color="textSecondary">
                  {tile.note}
                </Typography>
              )}
            </CardContent>
          </Card>
        </Grid>
      ))}
    </Grid>
  )
}

/** Різниця числом, а не відсотками: «+300 %» від одного лайка лише вводить в оману. */
function difference(value: number, before: number) {
  if (value === before) return 'Як і за попередній період'
  const delta = Math.abs(value - before).toLocaleString('uk-UA')
  return value > before ? `↑ на ${delta} більше, ніж раніше` : `↓ на ${delta} менше, ніж раніше`
}

/** Графіки й ті самі дані таблицею — для екранних читачів і точних чисел. */
function Activity({ daily }: { daily: DailyActivityDto[] }) {
  const [asTable, setAsTable] = useState(false)
  return (
    <Stack spacing={1}>
      <Suspense fallback={<Skeleton variant="rounded" height={320} />}>
        <StatsCharts daily={daily} />
      </Suspense>
      <Button size="small" onClick={() => setAsTable((v) => !v)} aria-expanded={asTable} sx={{ alignSelf: 'flex-start' }}>
        {asTable ? 'Сховати таблицю' : 'Показати таблицею'}
      </Button>
      {asTable && (
        <TableContainer sx={{ maxHeight: 360, border: 1, borderColor: 'divider', borderRadius: 1 }}>
          <Table size="small" stickyHeader>
            <TableHead>
              <TableRow>
                <TableCell>День</TableCell>
                <TableCell align="right">Перегляди</TableCell>
                <TableCell align="right">Лайки</TableCell>
                <TableCell align="right">Збереження</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {[...daily].reverse().map((d) => (
                <TableRow key={d.date}>
                  <TableCell>{formatFullDay(d.date)}</TableCell>
                  <TableCell align="right">{d.views}</TableCell>
                  <TableCell align="right">{d.likes}</TableCell>
                  <TableCell align="right">{d.saves}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Stack>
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
