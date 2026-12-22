import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import EditOutlined from '@mui/icons-material/EditOutlined'
import PrintOutlined from '@mui/icons-material/PrintOutlined'
import ShareOutlined from '@mui/icons-material/ShareOutlined'
import StarOutlined from '@mui/icons-material/StarOutlined'
import VerifiedOutlined from '@mui/icons-material/VerifiedOutlined'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router-dom'
import type { RecipeDetailDto } from '../../../api/types'
import { useNotify } from '../../../components/notify/useNotify'
import { FollowButton } from '../../users/FollowButton'
import { ratingsLabel } from '../../reviews/reviewLabels'
import { useAllergenNames } from '../../dictionaries/useDictionaries'
import { DIFFICULTY_LABELS, dietLabels, formatMinutes } from '../labels'
import { formatNumber } from './format'
import { LikeButton } from './LikeButton'
import { SaveButton } from '../../collections/SaveButton'

interface RecipeHeaderProps {
  recipe: RecipeDetailDto
  onOpenAssistant: () => void
}

/** Шапка: назва, автор із «Підписатися», рейтинг, параметри, мітки дієт і алергенів, дії (лайк, зберегти, поділитися, друк, редагувати). */
export function RecipeHeader({ recipe, onOpenAssistant }: RecipeHeaderProps) {
  const notify = useNotify()
  const allergenName = useAllergenNames()
  const diets = dietLabels(recipe)

  const share = async () => {
    const url = window.location.href
    try {
      if (navigator.share) {
        await navigator.share({ title: recipe.title, url })
      } else {
        await navigator.clipboard.writeText(url)
        notify('Посилання скопійовано.', { severity: 'success' })
      }
    } catch {
      // користувач закрив вікно «Поділитися» — це не помилка
    }
  }

  const facts = [
    recipe.prepMinutes !== null && { label: 'Підготовка', value: formatMinutes(recipe.prepMinutes) },
    recipe.cookMinutes !== null && { label: 'Приготування', value: formatMinutes(recipe.cookMinutes) },
    recipe.totalMinutes !== null && { label: 'Разом', value: formatMinutes(recipe.totalMinutes) },
    { label: 'Складність', value: DIFFICULTY_LABELS[recipe.difficulty] },
    { label: 'Порцій', value: String(recipe.servings) },
  ].filter((x): x is { label: string; value: string } => Boolean(x))

  return (
    <Stack spacing={2}>
      {(recipe.category || recipe.cuisine || recipe.isSignature) && (
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {recipe.isSignature && <Chip size="small" color="primary" label="Фірмовий" />}
          {recipe.category && (
            <Chip size="small" variant="outlined" clickable component={RouterLink} to={`/recipes?category=${recipe.category.slug}`} label={recipe.category.name} />
          )}
          {recipe.cuisine && (
            <Chip size="small" variant="outlined" clickable component={RouterLink} to={`/recipes?cuisine=${recipe.cuisine.slug}`} label={`${recipe.cuisine.name} кухня`} />
          )}
        </Stack>
      )}

      <Typography variant="h3" component="h1" sx={{ fontSize: { xs: '2rem', md: '2.6rem' }, fontWeight: 700 }}>
        {recipe.title}
      </Typography>

      {recipe.description && (
        <Typography variant="body1" color="textSecondary" sx={{ fontSize: '1.1rem' }}>
          {recipe.description}
        </Typography>
      )}

      <Stack direction="row" spacing={1.5} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
        <Avatar variant="rounded" src={recipe.author.avatarUrl ?? undefined} alt="">
          {recipe.author.displayName.charAt(0).toUpperCase()}
        </Avatar>
        <div>
          <Stack direction="row" spacing={0.5} sx={{ alignItems: 'center' }}>
            <Link component={RouterLink} to={`/u/${recipe.author.userName}`} underline="hover" color="inherit" sx={{ fontWeight: 600 }}>
              {recipe.author.displayName}
            </Link>
            {recipe.author.isVerified && <VerifiedOutlined sx={{ fontSize: 18 }} color="primary" aria-label="Верифікований кухар" />}
          </Stack>
          <Typography variant="body2" color="textSecondary">
            @{recipe.author.userName}
            {recipe.publishedAt && ` · ${new Date(recipe.publishedAt).toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', year: 'numeric' })}`}
          </Typography>
        </div>
        {!recipe.isOwner && (
          <Box sx={{ ml: { sm: 'auto' }, displayPrint: 'none' }}>
            <FollowButton userId={recipe.author.id} isFollowing={recipe.isAuthorFollowedByMe} size="small" />
          </Box>
        )}
      </Stack>

      {recipe.ratingCount > 0 && (
        <Link href="#reviews" underline="hover" color="inherit" sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, alignSelf: 'flex-start' }}>
          <StarOutlined color="warning" fontSize="small" />
          <Typography variant="body2" component="span">
            {formatNumber(recipe.ratingAverage)} · {ratingsLabel(recipe.ratingCount)}
          </Typography>
        </Link>
      )}

      <Stack
        component="dl"
        direction="row"
        useFlexGap
        sx={{ flexWrap: 'wrap', columnGap: 3, rowGap: 1, m: 0, '& dd': { m: 0, fontWeight: 600 } }}
      >
        {facts.map((f) => (
          <div key={f.label}>
            <Typography component="dt" variant="caption" color="textSecondary">
              {f.label}
            </Typography>
            <Typography component="dd" variant="body1">
              {f.value}
            </Typography>
          </div>
        ))}
      </Stack>

      {(diets.length > 0 || recipe.allergenSlugs.length > 0) && (
        <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {diets.map((d) => (
            <Chip key={d} size="small" color="success" variant="outlined" label={d} />
          ))}
          {recipe.allergenSlugs.map((a) => (
            <Chip key={a} size="small" color="warning" variant="outlined" label={`Містить: ${allergenName(a).toLowerCase()}`} />
          ))}
        </Stack>
      )}

      {recipe.status === 'Published' && (
        <Button variant="contained" startIcon={<AutoAwesomeOutlined />} onClick={onOpenAssistant} sx={{ alignSelf: 'flex-start', displayPrint: 'none' }}>
          Адаптувати з Culinary Assistant
        </Button>
      )}

      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap', displayPrint: 'none' }}>
        {recipe.status === 'Published' && <LikeButton recipe={recipe} />}
        {recipe.status === 'Published' && <SaveButton recipe={recipe} />}
        <Button variant="outlined" startIcon={<ShareOutlined />} onClick={() => void share()}>
          Поділитися
        </Button>
        <Button variant="outlined" startIcon={<PrintOutlined />} onClick={() => window.print()}>
          Друк
        </Button>
        {recipe.isOwner && (
          <Button variant="contained" startIcon={<EditOutlined />} component={RouterLink} to={`/recipes/${recipe.id}/edit`}>
            Редагувати
          </Button>
        )}
      </Stack>
    </Stack>
  )
}
