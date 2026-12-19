import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useParams } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { ACCESS_LABELS, type AccessLevel } from '../features/auth/types'

interface PagePlaceholderProps {
  title: string
  route: string
  access: AccessLevel
  /** Етап з плану розробки, на якому сторінка наповнюється */
  stage: number
  /** Що буде на сторінці (з карти сторінок специфікації) */
  items: string[]
  children?: ReactNode
}

/** Тимчасова сторінка-заглушка: показує маршрут, доступ і план вмісту. */
export function PagePlaceholder({ title, route, access, stage, items, children }: PagePlaceholderProps) {
  useDocumentTitle(title)
  const params = Object.entries(useParams())

  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="h4" component="h1" gutterBottom>
          {title}
        </Typography>
        <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
          <Chip size="small" label={route} sx={{ fontFamily: 'monospace' }} />
          <Chip size="small" variant="outlined" label={`Доступ: ${ACCESS_LABELS[access]}`} />
          <Chip size="small" color="primary" label={`Етап ${stage}`} />
          {params.map(([key, value]) => (
            <Chip key={key} size="small" variant="outlined" label={`${key} = ${value}`} />
          ))}
        </Stack>
      </Box>

      <Card>
        <CardContent>
          <Typography variant="subtitle1" gutterBottom>
            Сторінка в розробці. Тут буде:
          </Typography>
          <Box component="ul" sx={{ m: 0, pl: 3, color: 'text.secondary' }}>
            {items.map((item) => (
              <li key={item}>
                <Typography variant="body2">{item}</Typography>
              </li>
            ))}
          </Box>
        </CardContent>
      </Card>

      {children}
    </Stack>
  )
}
