import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { RecipeDetailDto } from '../../../api/types'
import { StepTimer } from './StepTimer'

export function StepsList({ steps }: { steps: RecipeDetailDto['steps'] }) {
  return (
    <Box component="section">
      <Typography variant="h5" component="h2" gutterBottom>
        Приготування
      </Typography>
      <Stack component="ol" spacing={3} sx={{ listStyle: 'none', p: 0, m: 0 }}>
        {steps.map((step) => (
          <Box component="li" key={step.id} sx={{ display: 'flex', gap: 2, breakInside: 'avoid' }}>
            <Box
              aria-hidden
              sx={{ flexShrink: 0, width: 36, height: 36, borderRadius: 1, display: 'grid', placeItems: 'center', bgcolor: 'primary.main', color: 'primary.contrastText', fontWeight: 700 }}
            >
              {step.number}
            </Box>
            <Stack spacing={1.5} sx={{ flexGrow: 1, minWidth: 0 }}>
              <Typography component="p" sx={{ whiteSpace: 'pre-line', fontSize: '1.05rem', lineHeight: 1.7 }}>
                <Box component="span" sx={{ position: 'absolute', width: '1px', height: '1px', m: '-1px', p: 0, overflow: 'hidden', clip: 'rect(0 0 0 0)', whiteSpace: 'nowrap', border: 0 }}>
                  Крок {step.number}.{' '}
                </Box>
                {step.text}
              </Typography>
              {step.timerSeconds !== null && <StepTimer seconds={step.timerSeconds} stepNumber={step.number} />}
              {step.image && (
                <Box
                  component="img"
                  src={step.image.url}
                  alt={`Крок ${step.number}`}
                  loading="lazy"
                  width={step.image.width}
                  height={step.image.height}
                  sx={{ display: 'block', width: '100%', maxWidth: 520, height: 'auto', borderRadius: 1 }}
                />
              )}
            </Stack>
          </Box>
        ))}
      </Stack>
    </Box>
  )
}
