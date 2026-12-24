import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'

interface CardRowProps<T> {
  title: string
  items: T[]
  itemKey: (item: T) => string
  renderItem: (item: T) => ReactNode
  /** Посилання «більше» праворуч від заголовка */
  more?: { to: string; label: string }
}

/** Ряд карток із заголовком: блоки головної, «Схожі рецепти», «Входить у сети меню». Порожній — не показується. */
export function CardRow<T>({ title, items, itemKey, renderItem, more }: CardRowProps<T>) {
  if (items.length === 0) return null
  return (
    <Box component="section" sx={{ displayPrint: 'none' }}>
      <Stack direction="row" useFlexGap sx={{ alignItems: 'baseline', justifyContent: 'space-between', flexWrap: 'wrap', columnGap: 2, mb: 1.5 }}>
        <Typography variant="h5" component="h2">
          {title}
        </Typography>
        {more && (
          <Link component={RouterLink} to={more.to} underline="hover">
            {more.label}
          </Link>
        )}
      </Stack>
      <Grid container spacing={2}>
        {items.map((item) => (
          <Grid key={itemKey(item)} size={{ xs: 12, sm: 6, md: 3 }}>
            {renderItem(item)}
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}
