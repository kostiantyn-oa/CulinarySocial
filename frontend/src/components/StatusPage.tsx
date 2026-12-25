import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'

interface StatusPageProps {
  /** «404» — для відомих кодів */
  code?: string
  title: string
  text: ReactNode
  /** Кнопки: що робити далі */
  children: ReactNode
}

/** Спільний вигляд сторінок помилок: що сталося й куди піти далі. */
export function StatusPage({ code, title, text, children }: StatusPageProps) {
  return (
    <Box sx={{ textAlign: 'center', py: { xs: 4, md: 8 }, px: 2, maxWidth: 560, mx: 'auto' }}>
      {code && (
        <Typography variant="h2" component="p" sx={{ fontWeight: 700 }}>
          {code}
        </Typography>
      )}
      <Typography variant="h5" component="h1" gutterBottom>
        {title}
      </Typography>
      <Typography color="textSecondary" component="div" sx={{ mb: 3, overflowWrap: 'anywhere' }}>
        {text}
      </Typography>
      <Stack direction="row" spacing={1} useFlexGap sx={{ justifyContent: 'center', flexWrap: 'wrap' }}>
        {children}
      </Stack>
    </Box>
  )
}
