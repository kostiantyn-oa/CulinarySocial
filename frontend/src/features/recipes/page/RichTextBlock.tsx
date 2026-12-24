import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'
import { RICH_TEXT_SX } from './richTextSx'

/**
 * HTML з TinyMCE. Безпечно вставляти: на сервері його вже пропущено крізь HtmlSanitizer
 * за білим списком (без script, атрибутів on*, javascript:, img, iframe).
 */
export function RichTextBlock({ title, html }: { title: string; html: string }) {
  return (
    <Box component="section">
      <Typography variant="h5" component="h2" gutterBottom>
        {title}
      </Typography>
      <Box sx={RICH_TEXT_SX} dangerouslySetInnerHTML={{ __html: html }} />
    </Box>
  )
}
