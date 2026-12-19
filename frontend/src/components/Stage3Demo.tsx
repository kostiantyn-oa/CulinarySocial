import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Chip from '@mui/material/Chip'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { IngredientDto, MediaResponse } from '../api/types'
import { useAuth } from '../features/auth/useAuth'
import { IngredientAutocomplete } from '../features/dictionaries/IngredientAutocomplete'
import { useAllergenNames, useUnits } from '../features/dictionaries/useDictionaries'
import { ImageUpload } from '../features/media/ImageUpload'

/** Тимчасова вітрина компонентів етапу 3 (приберемо на етапі 5 разом із вітриною дизайн-системи). */
export function Stage3Demo() {
  const { user } = useAuth()
  const [ingredient, setIngredient] = useState<IngredientDto | null>(null)
  const [photo, setPhoto] = useState<MediaResponse | null>(null)
  const allergenName = useAllergenNames()
  const { data: units = [] } = useUnits()

  return (
    <Card>
      <CardContent>
        <Stack spacing={3}>
          <Typography variant="h6">Довідники та медіа (етап 3)</Typography>

          <Stack spacing={1.5} sx={{ maxWidth: 480 }}>
            <IngredientAutocomplete value={ingredient} onChange={setIngredient} />
            {ingredient && (
              <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: 'wrap' }}>
                {ingredient.isVegan && <Chip size="small" color="primary" label="Веганське" />}
                {!ingredient.isVegan && ingredient.isVegetarian && <Chip size="small" color="primary" label="Вегетаріанське" />}
                {ingredient.isBasic && <Chip size="small" variant="outlined" label="Базовий продукт" />}
                {ingredient.status === 'Pending' && <Chip size="small" variant="outlined" label="На модерації" />}
                {ingredient.allergens.map((slug) => (
                  <Chip key={slug} size="small" variant="outlined" color="warning" label={allergenName(slug)} />
                ))}
              </Stack>
            )}
            <Typography variant="body2" color="text.secondary">
              Спробуйте: «бульба», «сир», «бор». Нового інгредієнта немає — авторизовані можуть його запропонувати.
            </Typography>
          </Stack>

          <Stack spacing={1}>
            <Typography variant="subtitle2">Одиниці ({units.length})</Typography>
            <Stack direction="row" useFlexGap spacing={0.75} sx={{ flexWrap: 'wrap' }}>
              {units.map((u) => (
                <Chip key={u.id} size="small" variant="outlined" label={u.abbreviation} title={u.name} />
              ))}
            </Stack>
          </Stack>

          {user ? (
            <ImageUpload value={photo} onChange={setPhoto} label="Завантаження фото" />
          ) : (
            <Alert severity="info">Увійдіть, щоб перевірити завантаження фото.</Alert>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
