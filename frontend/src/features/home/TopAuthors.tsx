import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import Grid from '@mui/material/Grid'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { TopAuthorDto } from '../../api/types'
import { plural } from '../../lib/plural'
import { FollowButton } from '../users/FollowButton'
import { UserAvatar, UserName } from '../users/UserLabel'

/** «Топ авторів»: лайки й відгуки на їхніх рецептах за 30 днів. */
export function TopAuthors({ authors }: { authors: TopAuthorDto[] }) {
  if (authors.length === 0) return null
  return (
    <Box component="section">
      <Typography variant="h5" component="h2">
        Топ авторів
      </Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
        За лайками й відгуками на їхніх рецептах за останні 30 днів
      </Typography>
      <Grid container spacing={2}>
        {authors.map(({ author, likesCount, reviewsCount, isFollowedByMe }) => (
          <Grid key={author.id} size={{ xs: 12, sm: 6, md: 4 }}>
            <Card sx={{ p: 2, height: '100%' }}>
              <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
                <UserAvatar user={author} />
                <Box sx={{ flexGrow: 1, minWidth: 120 }}>
                  <UserName user={author} />
                  <Typography variant="body2" color="text.secondary">
                    {likesCount} {plural(likesCount, ['лайк', 'лайки', 'лайків'])} · {reviewsCount} {plural(reviewsCount, ['відгук', 'відгуки', 'відгуків'])}
                  </Typography>
                </Box>
                <FollowButton userId={author.id} isFollowing={isFollowedByMe} size="small" />
              </Stack>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}
