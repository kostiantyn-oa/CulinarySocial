import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { RecognizedProductsDto } from '../../api/types'
import { AssistantAnswer } from './AssistantAnswer'

interface RecognizedProductsProps {
  result: RecognizedProductsDto
  confirmLabel: string
  onConfirm: (ids: string[]) => void
}

/** Підтвердження розпізнаного (специфікація): зайве прибирається, і лише потім — пошук. */
export function RecognizedProducts({ result, confirmLabel, onConfirm }: RecognizedProductsProps) {
  const [products, setProducts] = useState(result.products)

  const content = (
    <>
      {products.length > 0 ? (
        <>
          <Typography variant="body2">Перевірте список і приберіть зайве:</Typography>
          <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {products.map((p) => (
              <Chip key={p.id} label={p.name} onDelete={() => setProducts((list) => list.filter((x) => x.id !== p.id))} />
            ))}
          </Stack>
        </>
      ) : (
        <Typography variant="body2">Продуктів не розпізнано. Спробуйте інакше або додайте їх зі списку.</Typography>
      )}
      {result.unknown.length > 0 && (
        <Alert severity="info">Немає в нашому довіднику: {result.unknown.join(', ')}. У пошуку їх не враховано.</Alert>
      )}
      {products.length > 0 && (
        <Button variant="contained" onClick={() => onConfirm(products.map((p) => p.id))} sx={{ alignSelf: 'flex-start' }}>
          {confirmLabel}
        </Button>
      )}
    </>
  )

  return result.meta ? (
    <AssistantAnswer meta={result.meta} caption="Розпізнав ШІ — можливі помилки">
      {content}
    </AssistantAnswer>
  ) : (
    <Stack spacing={2}>{content}</Stack>
  )
}
