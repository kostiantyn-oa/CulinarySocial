import { useState, type ReactNode } from 'react'
import ThumbDownOutlined from '@mui/icons-material/ThumbDownOutlined'
import ThumbUpOutlined from '@mui/icons-material/ThumbUpOutlined'
import Box from '@mui/material/Box'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { assistantApi } from '../../api/assistant'
import { getErrorMessage } from '../../api/problem'
import type { AssistantMeta } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'

interface AssistantAnswerProps {
  meta: AssistantMeta
  /** Підпис; за замовчуванням — «Порада ШІ, а не автора рецепта» */
  caption?: string
  /** Дисклеймер про алергії — для порад, де йдеться про продукти */
  showDisclaimer?: boolean
  children: ReactNode
}

/** Рамка відповіді ШІ: візуально відокремлена від тексту автора й підписана (специфікація). */
export function AssistantAnswer({ meta, caption = 'Порада ШІ, а не автора рецепта', showDisclaimer, children }: AssistantAnswerProps) {
  return (
    <Box
      component="section"
      aria-label="Відповідь Culinary Assistant"
      sx={{ border: 1, borderColor: 'divider', borderLeft: 4, borderLeftColor: 'primary.main', borderRadius: 1, bgcolor: 'action.hover', p: 2 }}
    >
      <Stack spacing={2}>
        <Typography variant="caption" color="textSecondary">
          {caption}
          {meta.fromCache && ' · збережена відповідь, запит не витрачено'}
        </Typography>
        {children}
        {showDisclaimer && (
          <Typography variant="caption" color="textSecondary">
            Перевіряйте склад продуктів. Помічник не замінює консультацію лікаря.
          </Typography>
        )}
        <AnswerFeedback key={meta.requestId} requestId={meta.requestId} />
      </Stack>
    </Box>
  )
}

/** «Корисно / некорисно» — для статистики в адмінці. */
export function AnswerFeedback({ requestId }: { requestId: string }) {
  const notify = useNotify()
  const [value, setValue] = useState<boolean | null>(null)

  const send = async (isPositive: boolean) => {
    const previous = value
    setValue(isPositive) // одразу, не чекаючи відповіді
    try {
      await assistantApi.feedback({ requestId, isPositive })
    } catch (e) {
      setValue(previous)
      notify(getErrorMessage(e), { severity: 'error' })
    }
  }

  return (
    <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
      <Typography variant="body2" color="textSecondary" sx={{ mr: 0.5 }} aria-live="polite">
        {value === null ? 'Чи корисна відповідь?' : 'Дякуємо за оцінку!'}
      </Typography>
      <IconButton size="small" aria-label="Корисно" aria-pressed={value === true} color={value === true ? 'primary' : 'default'} onClick={() => void send(true)}>
        <ThumbUpOutlined fontSize="small" />
      </IconButton>
      <IconButton size="small" aria-label="Некорисно" aria-pressed={value === false} color={value === false ? 'primary' : 'default'} onClick={() => void send(false)}>
        <ThumbDownOutlined fontSize="small" />
      </IconButton>
    </Stack>
  )
}
