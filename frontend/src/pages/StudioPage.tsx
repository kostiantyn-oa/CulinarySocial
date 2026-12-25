import AddOutlined from '@mui/icons-material/AddOutlined'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import ToggleButton from '@mui/material/ToggleButton'
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup'
import Typography from '@mui/material/Typography'
import { Link as RouterLink, useSearchParams } from 'react-router-dom'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { hasRole, useCurrentUser } from '../features/auth/useCurrentUser'
import { StudioMenus } from '../features/studio/StudioMenus'
import { StudioPosts } from '../features/studio/StudioPosts'
import { StudioRecipes } from '../features/studio/StudioRecipes'
import { StudioStats } from '../features/studio/stats/StudioStats'

const SECTIONS = [
  { value: 'recipes', label: 'Рецепти', create: { to: '/recipes/new', label: 'Новий рецепт' }, content: <StudioRecipes /> },
  { value: 'blog', label: 'Блог', create: { to: '/blog/new', label: 'Новий пост' }, content: <StudioPosts /> },
  { value: 'menus', label: 'Сети меню', create: { to: '/menus/new', label: 'Новий сет' }, content: <StudioMenus /> },
  { value: 'stats', label: 'Статистика', create: null, content: <StudioStats /> },
] as const

/** Студія. Звичайний користувач бачить лише «Рецепти»; кухар — ще й «Блог», «Сети меню» й «Статистику» (розділ — ?section=). */
export default function StudioPage() {
  useDocumentTitle('Студія')
  const user = useCurrentUser()
  const [params, setParams] = useSearchParams()
  const isChef = hasRole(user, 'Chef')
  const section = (isChef && SECTIONS.find((s) => s.value === params.get('section'))) || SECTIONS[0]

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ justifyContent: 'space-between', alignItems: { sm: 'center' } }}>
        <div>
          <Typography variant="h4" component="h1">
            Студія
          </Typography>
          {!isChef && <Typography color="textSecondary">Мої рецепти</Typography>}
        </div>
        {section.create && (
          <Button variant="contained" startIcon={<AddOutlined />} component={RouterLink} to={section.create.to}>
            {section.create.label}
          </Button>
        )}
      </Stack>

      {isChef && (
        <ToggleButtonGroup
          exclusive
          size="small"
          value={section.value}
          aria-label="Розділ студії"
          sx={{ maxWidth: '100%', overflowX: 'auto' }} // на вузькому телефоні чотири розділи гортаються
          onChange={(_, value: string | null) => {
            if (value) setParams(value === 'recipes' ? {} : { section: value })
          }}
        >
          {SECTIONS.map((s) => (
            <ToggleButton key={s.value} value={s.value} sx={{ textTransform: 'none', px: { xs: 1.25, sm: 2 }, whiteSpace: 'nowrap' }}>
              {s.label}
            </ToggleButton>
          ))}
        </ToggleButtonGroup>
      )}

      {section.content}
    </Stack>
  )
}
