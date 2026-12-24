/** Вигляд тексту з TinyMCE — спільний для рецептів і блогу */
export const RICH_TEXT_SX = {
  fontSize: '1.05rem',
  lineHeight: 1.7,
  overflowWrap: 'anywhere',
  '& h2, & h3, & h4': { mt: 2, mb: 1, lineHeight: 1.3 },
  '& p': { my: 1 },
  '& blockquote': { borderLeft: 3, borderColor: 'primary.main', pl: 2, ml: 0, color: 'text.secondary' },
  '& a': { color: 'primary.main' },
} as const
