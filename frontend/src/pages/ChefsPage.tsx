import { useEffect, useState } from 'react'
import SearchOutlined from '@mui/icons-material/SearchOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import InputAdornment from '@mui/material/InputAdornment'
import MenuItem from '@mui/material/MenuItem'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { chefsApi } from '../api/chefs'
import { getErrorMessage } from '../api/problem'
import type { ChefCardDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { SPECIALIZATIONS, SPECIALIZATION_LABELS, isSpecialization } from '../features/chefs/chefLabels'
import { FollowButton } from '../features/users/FollowButton'
import { UserAvatar, UserName } from '../features/users/UserLabel'
import { useDebouncedValue } from '../hooks/useDebouncedValue'
import { plural } from '../lib/plural'

const PAGE_SIZE = 12

/** /chefs — верифіковані кухарі: пошук і фільтр за спеціалізацією, усе в URL. */
export default function ChefsPage() {
  useDocumentTitle('Кухарі')
  const [params, setParams] = useSearchParams()
  const q = params.get('q') ?? ''
  const rawSpecialization = params.get('specialization')
  const specialization = isSpecialization(rawSpecialization) ? rawSpecialization : undefined
  const page = Math.max(1, Number(params.get('page')) || 1)

  const update = (patch: Record<string, string | null>, replace = false) => {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [key, value] of Object.entries(patch)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setParams(next, { replace })
  }

  const [text, setText] = useState(q)
  const debounced = useDebouncedValue(text.trim(), 400)
  useEffect(() => {
    if (debounced !== q) update({ q: debounced }, true)
    // eslint-disable-next-line react-hooks/exhaustive-deps -- реагуємо лише на введений текст
  }, [debounced])

  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['chefs', { q, specialization, page }],
    queryFn: ({ signal }) => chefsApi.list({ q: q || undefined, specialization, page, pageSize: PAGE_SIZE }, signal),
    placeholderData: keepPreviousData,
  })
  const pages = data ? Math.ceil(data.totalCount / PAGE_SIZE) : 0

  return (
    <Stack spacing={3}>
      <div>
        <Typography variant="h4" component="h1">
          Кухарі
        </Typography>
        <Typography color="textSecondary">Професіонали з підтвердженим досвідом</Typography>
      </div>

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
        <TextField
          type="search"
          size="small"
          fullWidth
          placeholder="Ім'я або @username"
          value={text}
          onChange={(e) => setText(e.target.value)}
          slotProps={{
            htmlInput: { 'aria-label': 'Пошук кухарів', maxLength: 100 },
            input: { startAdornment: <InputAdornment position="start"><SearchOutlined fontSize="small" /></InputAdornment> },
          }}
        />
        <TextField
          select
          size="small"
          label="Спеціалізація"
          value={specialization ?? ''}
          onChange={(e) => update({ specialization: e.target.value })}
          sx={{ minWidth: 260 }}
        >
          <MenuItem value="">Будь-яка</MenuItem>
          {SPECIALIZATIONS.map((s) => (
            <MenuItem key={s} value={s}>
              {SPECIALIZATION_LABELS[s]}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      {isPending && <CircularProgress aria-label="Завантаження кухарів" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && data.items.length === 0 && (
        <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
          <Typography color="textSecondary">{q || specialization ? 'Таких кухарів поки немає. Змініть пошук або спеціалізацію.' : 'Верифікованих кухарів поки немає.'}</Typography>
          <Button variant="outlined" component={RouterLink} to="/verification">
            Стати кухарем
          </Button>
        </Stack>
      )}
      {data && data.items.length > 0 && (
        <Grid container spacing={2} sx={{ opacity: isFetching ? 0.6 : 1 }}>
          {data.items.map((chef) => (
            <Grid key={chef.author.id} size={{ xs: 12, md: 6 }}>
              <ChefCard chef={chef} />
            </Grid>
          ))}
        </Grid>
      )}
      {pages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center' }}>
          <Pagination
            count={pages}
            page={Math.min(page, pages)}
            onChange={(_, value) => {
              const next = new URLSearchParams(params)
              next.set('page', String(value))
              setParams(next)
            }}
          />
        </Box>
      )}
    </Stack>
  )
}

function ChefCard({ chef }: { chef: ChefCardDto }) {
  const facts = [
    chef.city,
    `${chef.recipesCount} ${plural(chef.recipesCount, ['рецепт', 'рецепти', 'рецептів'])}`,
    `${chef.followersCount} ${plural(chef.followersCount, ['підписник', 'підписники', 'підписників'])}`,
  ].filter(Boolean)

  return (
    <Card sx={{ p: 2, height: '100%' }}>
      <Stack direction="row" spacing={2} sx={{ alignItems: 'flex-start' }}>
        <UserAvatar user={chef.author} size={64} />
        <Stack spacing={1} sx={{ flexGrow: 1, minWidth: 0 }}>
          <div>
            <UserName user={chef.author} />
            <Typography variant="body2" color="textSecondary">
              {facts.join(' · ')}
            </Typography>
          </div>
          {chef.specializations.length > 0 && (
            <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
              {chef.specializations.map((s) => (
                <Chip key={s} size="small" variant="outlined" label={SPECIALIZATION_LABELS[s]} />
              ))}
            </Stack>
          )}
          {chef.bio && (
            <Typography variant="body2" sx={{ display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
              {chef.bio}
            </Typography>
          )}
          <Box>
            <FollowButton userId={chef.author.id} isFollowing={chef.isFollowedByMe} size="small" />
          </Box>
        </Stack>
      </Stack>
    </Card>
  )
}
