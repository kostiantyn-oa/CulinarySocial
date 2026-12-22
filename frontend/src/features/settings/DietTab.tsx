import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import FormControlLabel from '@mui/material/FormControlLabel'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { meApi } from '../../api/me'
import { getErrorMessage } from '../../api/problem'
import type { Diet, DietProfileDto, IngredientDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { IngredientAutocomplete } from '../dictionaries/IngredientAutocomplete'
import { useDictionary } from '../dictionaries/useDictionaries'

const DIETS: { value: Diet; label: string }[] = [
  { value: 'Vegan', label: 'Веганська' },
  { value: 'Vegetarian', label: 'Вегетаріанська' },
  { value: 'GlutenFree', label: 'Без глютену' },
  { value: 'LactoseFree', label: 'Без лактози' },
]

const toggle = <T,>(list: T[], value: T) => (list.includes(value) ? list.filter((x) => x !== value) : [...list, value])

export function DietTab() {
  const { data, isPending, isError, error } = useQuery({ queryKey: ['me', 'diet-profile'], queryFn: meApi.dietProfile })
  if (isPending) return <CircularProgress aria-label="Завантаження" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  return <DietForm initial={data} />
}

/** Харчовий профіль: банер «Містить ваш алерген» на рецептах і перемикач у каталозі. Бачите лише ви. */
function DietForm({ initial }: { initial: DietProfileDto }) {
  const queryClient = useQueryClient()
  const notify = useNotify()
  const { data: allergens = [] } = useDictionary('allergens')
  const [allergenIds, setAllergenIds] = useState(initial.allergenIds)
  const [diets, setDiets] = useState(initial.diets)
  const [disliked, setDisliked] = useState<IngredientDto[]>(initial.dislikedIngredients)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const save = async () => {
    setSaving(true)
    setError(null)
    try {
      const saved = await meApi.updateDietProfile({ allergenIds, diets, dislikedIngredientIds: disliked.map((i) => i.id) })
      queryClient.setQueryData(['me', 'diet-profile'], saved)
      void queryClient.invalidateQueries({ queryKey: ['recipes', 'catalog'] })
      notify('Харчовий профіль збережено.', { severity: 'success' })
    } catch (e) {
      setError(getErrorMessage(e))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Stack spacing={3} sx={{ maxWidth: 720 }}>
      <Alert severity="info" icon={false}>
        Харчовий профіль бачите лише ви. Він потрібен, щоб попереджати про алергени на сторінці рецепта
        і фільтрувати каталог перемикачем «Врахувати мій харчовий профіль».
      </Alert>
      {error && <Alert severity="error">{error}</Alert>}

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0 }}>
        <Typography component="legend" variant="subtitle1">
          Алергени та непереносимість
        </Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(3, 1fr)' } }}>
          {allergens.map((a) => (
            <FormControlLabel
              key={a.id}
              control={<Checkbox checked={allergenIds.includes(a.id)} onChange={() => setAllergenIds(toggle(allergenIds, a.id))} />}
              label={a.name}
            />
          ))}
        </Box>
      </Box>

      <Box component="fieldset" sx={{ border: 0, p: 0, m: 0 }}>
        <Typography component="legend" variant="subtitle1">
          Дієта
        </Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, auto)' } }}>
          {DIETS.map((d) => (
            <FormControlLabel
              key={d.value}
              control={<Checkbox checked={diets.includes(d.value)} onChange={() => setDiets(toggle(diets, d.value))} />}
              label={d.label}
            />
          ))}
        </Box>
      </Box>

      <Stack spacing={1}>
        <Typography variant="subtitle1">Не люблю</Typography>
        <IngredientAutocomplete
          label="Додати інгредієнт"
          size="small"
          allowSuggest={false}
          value={null}
          onChange={(ingredient) => {
            if (ingredient && !disliked.some((i) => i.id === ingredient.id)) setDisliked([...disliked, ingredient])
          }}
        />
        {disliked.length > 0 && (
          <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
            {disliked.map((i) => (
              <Chip key={i.id} label={i.name} onDelete={() => setDisliked(disliked.filter((x) => x.id !== i.id))} />
            ))}
          </Stack>
        )}
      </Stack>

      <Box>
        <Button variant="contained" onClick={() => void save()} disabled={saving}>
          {saving ? 'Збереження…' : 'Зберегти харчовий профіль'}
        </Button>
      </Box>
    </Stack>
  )
}
