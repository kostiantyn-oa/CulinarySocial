import { useMemo } from 'react'
import Box from '@mui/material/Box'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { MediaRef, RecipeCardDto } from '../../api/types'
import { YouTubeFrame } from '../../components/YouTubeFrame'
import { RICH_TEXT_SX } from '../recipes/page/richTextSx'
import { splitArticle, type Embed } from './embeds'
import { RecipeEmbedCard } from './RecipeEmbedCard'

interface ArticleContentProps {
  html: string
  images: MediaRef[]
  recipes: RecipeCardDto[]
  title: string
}

/** Текст поста. HTML уже очищено на сервері за білим списком; мітки data-embed замінюємо компонентами. */
export function ArticleContent({ html, images, recipes, title }: ArticleContentProps) {
  const parts = useMemo(() => splitArticle(html), [html])

  const renderEmbed = (embed: Embed) => {
    if (embed.kind === 'youtube') return <YouTubeFrame videoId={embed.id} title={title} />
    if (embed.kind === 'recipe') return <RecipeEmbedCard recipe={recipes.find((r) => r.id === embed.id) ?? null} />
    const image = images.find((i) => i.id === embed.id)
    return image ? <ArticleImage image={image} caption={embed.caption} /> : null
  }

  return (
    <Stack spacing={2}>
      {parts.map((part, index) =>
        part.type === 'html' ? (
          <Box key={index} sx={{ ...RICH_TEXT_SX, '& > :first-of-type': { mt: 0 } }} dangerouslySetInnerHTML={{ __html: part.html }} />
        ) : (
          <Box key={index} sx={part.embed.kind === 'youtube' ? { displayPrint: 'none' } : undefined}>
            {renderEmbed(part.embed)}
          </Box>
        ),
      )}
    </Stack>
  )
}

function ArticleImage({ image, caption }: { image: MediaRef; caption: string | null }) {
  return (
    <Box component="figure" sx={{ m: 0 }}>
      {/* висоту обмежуємо: вертикальне фото з телефона не займе два екрани */}
      <Box
        component="img"
        src={image.url}
        alt={caption ?? ''}
        width={image.width}
        height={image.height}
        loading="lazy"
        sx={{ display: 'block', width: 'auto', height: 'auto', maxWidth: '100%', maxHeight: '80vh', mx: 'auto', borderRadius: 1 }}
      />
      {caption && (
        <Typography component="figcaption" variant="body2" color="textSecondary" sx={{ mt: 1, textAlign: 'center' }}>
          {caption}
        </Typography>
      )}
    </Box>
  )
}
