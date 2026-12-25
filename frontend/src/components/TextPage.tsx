import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'

/** Сторінка суцільного тексту: «Правила», «Про проєкт». */
export function TextPage({ title, lead, children }: { title: string; lead: ReactNode; children: ReactNode }) {
  return (
    <Stack component="article" spacing={4} sx={{ maxWidth: 760, mx: 'auto', width: '100%' }}>
      <Box>
        <Typography variant="h3" component="h1" gutterBottom sx={{ fontSize: { xs: '2rem', md: '2.6rem' }, fontWeight: 700 }}>
          {title}
        </Typography>
        <Typography color="textSecondary" sx={{ fontSize: '1.1rem' }}>
          {lead}
        </Typography>
      </Box>
      {children}
    </Stack>
  )
}

export function TextSection({ title, items, children }: { title: string; items?: ReactNode[]; children?: ReactNode }) {
  return (
    <Box component="section">
      <Typography variant="h5" component="h2" gutterBottom>
        {title}
      </Typography>
      {children && (
        <Typography component="div" sx={{ lineHeight: 1.7 }}>
          {children}
        </Typography>
      )}
      {items && (
        <Stack component="ul" spacing={1} sx={{ m: 0, mt: children ? 1.5 : 0, pl: 3 }}>
          {items.map((item, i) => (
            <Typography component="li" key={i} sx={{ lineHeight: 1.7 }}>
              {item}
            </Typography>
          ))}
        </Stack>
      )}
    </Box>
  )
}
