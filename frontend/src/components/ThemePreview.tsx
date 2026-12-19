import { useState } from 'react'
import Avatar from '@mui/material/Avatar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { ThemeSwitcher } from '../theme/ThemeSwitcher'

/** Вітрина дизайн-системи для перевірки режимів і акцентів (тимчасово на головній). */
export function ThemePreview() {
  const [tab, setTab] = useState(0)

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>
          <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
            <Typography variant="h6">Дизайн-система</Typography>
            <ThemeSwitcher />
          </Stack>

          <Tabs value={tab} onChange={(_, value: number) => setTab(value)}>
            <Tab label="Рецепти" />
            <Tab label="Блог" />
            <Tab label="Сети меню" />
          </Tabs>

          <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
            <Button variant="contained">Зберегти</Button>
            <Button variant="outlined">Підписатися</Button>
            <Button>Скасувати</Button>
            <Button variant="contained" disabled>
              Неактивна
            </Button>
          </Stack>

          <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap', alignItems: 'center' }}>
            <Chip label="Фірмовий" color="primary" size="small" />
            <Chip label="Веганське" variant="outlined" size="small" />
            <Chip label="Містить горіхи" size="small" />
            <Avatar>О</Avatar>
            <Link href="#" onClick={(e) => e.preventDefault()}>
              Посилання на рецепт
            </Link>
          </Stack>

          <Box sx={{ maxWidth: 360 }}>
            <TextField label="Назва рецепта" size="small" fullWidth placeholder="Борщ полтавський" />
          </Box>

          <Typography variant="body2" color="text.secondary">
            Другорядний текст. Заокруглення 4px, картки з рамкою 1px, без тіней.
          </Typography>
        </Stack>
      </CardContent>
    </Card>
  )
}
