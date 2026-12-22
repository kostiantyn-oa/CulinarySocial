import { useState } from 'react'
import AutoAwesomeOutlined from '@mui/icons-material/AutoAwesomeOutlined'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import Box from '@mui/material/Box'
import Link from '@mui/material/Link'
import Drawer from '@mui/material/Drawer'
import IconButton from '@mui/material/IconButton'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { adaptationsApi } from '../../api/adaptations'
import type { RecipeDetailDto } from '../../api/types'
import { SaveVersionDialog } from '../adaptations/SaveVersionDialog'
import { adaptationKeys } from '../adaptations/adaptationKeys'
import type { VersionDraft } from '../adaptations/versionDraft'
import { AssistantQuota } from './AssistantQuota'
import { ChatTab } from './ChatTab'
import { DietTab } from './DietTab'
import { ServingsTab } from './ServingsTab'
import { SubstituteTab } from './SubstituteTab'
import type { AssistantTab, AssistantTarget } from './assistantState'

const TABS: { value: AssistantTab; label: string }[] = [
  { value: 'substitute', label: 'Заміна' },
  { value: 'diet', label: 'Дієта' },
  { value: 'servings', label: 'Порції' },
  { value: 'ask', label: 'Питання' },
]

interface AssistantPanelProps {
  recipe: RecipeDetailDto
  open: boolean
  target: AssistantTarget
  onClose: () => void
}

/**
 * Бічна панель Culinary Assistant. Вкладки не розмонтовуються: відповідь лишається,
 * коли користувач перемикає вкладку або закриває панель, щоб глянути на рецепт.
 */
export function AssistantPanel({ recipe, open, target, onClose }: AssistantPanelProps) {
  const [tab, setTab] = useState(target.tab)
  const versions = useQuery({ queryKey: adaptationKeys.mine(recipe.id), queryFn: () => adaptationsApi.mine(recipe.id), enabled: open }).data ?? []
  const [draft, setDraft] = useState<VersionDraft | null>(null)

  return (
    <Drawer
      anchor="right"
      open={open}
      onClose={onClose}
      keepMounted
      slotProps={{ paper: { sx: { width: { xs: '100%', sm: 460 } }, 'aria-label': 'Culinary Assistant', role: 'dialog' } }}
      sx={{ displayPrint: 'none' }}
    >
      <Stack direction="row" spacing={1} sx={{ alignItems: 'center', px: 2.5, pt: 2 }}>
        <AutoAwesomeOutlined color="primary" />
        <Typography variant="h6" component="h2" sx={{ flexGrow: 1 }}>
          Culinary Assistant
        </Typography>
        <IconButton onClick={onClose} aria-label="Закрити" edge="end">
          <CloseOutlined />
        </IconButton>
      </Stack>

      <Box sx={{ px: 2.5 }}>
        <AssistantQuota enabled={open} />
      </Box>

      <Tabs value={tab} onChange={(_, value: AssistantTab) => setTab(value)} variant="fullWidth" sx={{ borderBottom: 1, borderColor: 'divider', flexShrink: 0, '& .MuiTab-root': { minWidth: 0 } }}>
        {TABS.map((t) => (
          <Tab key={t.value} value={t.value} label={t.label} id={`assistant-tab-${t.value}`} aria-controls={`assistant-panel-${t.value}`} />
        ))}
      </Tabs>

      <Box sx={{ p: 2.5, overflowY: 'auto', flexGrow: 1 }}>
        {versions.length > 0 && (
          <Typography variant="body2" sx={{ mb: 2.5, overflowWrap: 'anywhere' }}>
            Мої версії:{' '}
            {versions.map((v, index) => (
              <span key={v.id}>
                {index > 0 && ', '}
                <Link component={RouterLink} to={`/my-versions/${v.id}`}>
                  {v.title}
                </Link>
              </span>
            ))}
          </Typography>
        )}
        {TABS.map((t) => (
          <Box key={t.value} role="tabpanel" id={`assistant-panel-${t.value}`} aria-labelledby={`assistant-tab-${t.value}`} hidden={tab !== t.value}>
            {t.value === 'substitute' && <SubstituteTab recipe={recipe} initialItemId={target.itemId ?? null} onSave={setDraft} />}
            {t.value === 'diet' && <DietTab recipe={recipe} initialDiet={target.diet ?? null} onSave={setDraft} />}
            {t.value === 'ask' && <ChatTab recipe={recipe} />}
            {t.value === 'servings' && <ServingsTab recipe={recipe} initialServings={target.servings ?? null} onSave={setDraft} />}
          </Box>
        ))}
      </Box>

      {draft && <SaveVersionDialog recipeId={recipe.id} draft={draft} versions={versions} onClose={() => setDraft(null)} />}
    </Drawer>
  )
}
