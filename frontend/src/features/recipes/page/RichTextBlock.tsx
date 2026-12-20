import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'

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
      <Box
        sx={{
          fontSize: '1.05rem',
          lineHeight: 1.7,
          '& h2, & h3, & h4': { mt: 2, mb: 1, lineHeight: 1.3 },
          '& p': { my: 1 },
          '& blockquote': { borderLeft: 3, borderColor: 'primary.main', pl: 2, ml: 0, color: 'text.secondary' },
          '& a': { color: 'primary.main' },
        }}
        dangerouslySetInnerHTML={{ __html: html }}
      />
    </Box>
  )
}
