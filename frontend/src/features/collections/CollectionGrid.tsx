import CollectionsBookmarkOutlined from '@mui/icons-material/CollectionsBookmarkOutlined'
import LockOutlined from '@mui/icons-material/LockOutlined'
import PublicOutlined from '@mui/icons-material/PublicOutlined'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { CollectionSummaryDto } from '../../api/types'
import { plural } from '../../lib/plural'

/** Сітка колекцій: «Мої колекції» (з позначкою приватності) і вкладка профілю. */
export function CollectionGrid({ collections, showVisibility = false }: { collections: CollectionSummaryDto[]; showVisibility?: boolean }) {
  return (
    <Grid container spacing={2}>
      {collections.map((c) => (
        <Grid key={c.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
          <Card sx={{ height: '100%' }}>
            <CardActionArea component={RouterLink} to={`/collections/${c.id}`} sx={{ height: '100%', display: 'flex', flexDirection: 'column', alignItems: 'stretch', justifyContent: 'flex-start' }}>
              {c.cover ? (
                <Box component="img" src={c.cover.url} alt="" loading="lazy" sx={{ display: 'block', width: '100%', aspectRatio: '16 / 9', objectFit: 'cover' }} />
              ) : (
                <Box sx={{ aspectRatio: '16 / 9', display: 'grid', placeItems: 'center', bgcolor: 'action.hover', color: 'text.disabled' }}>
                  <CollectionsBookmarkOutlined fontSize="large" />
                </Box>
              )}
              <CardContent>
                <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
                  {c.name}
                </Typography>
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center', color: 'text.secondary' }}>
                  <Typography variant="body2">
                    {c.recipesCount} {plural(c.recipesCount, ['рецепт', 'рецепти', 'рецептів'])}
                  </Typography>
                  {showVisibility && (
                    <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
                      {c.isPublic ? <PublicOutlined sx={{ fontSize: 16 }} /> : <LockOutlined sx={{ fontSize: 16 }} />}
                      <Typography variant="body2">{c.isPublic ? 'Публічна' : 'Приватна'}</Typography>
                    </Stack>
                  )}
                </Stack>
              </CardContent>
            </CardActionArea>
          </Card>
        </Grid>
      ))}
    </Grid>
  )
}
