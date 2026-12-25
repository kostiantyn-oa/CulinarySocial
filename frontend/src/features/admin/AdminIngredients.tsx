import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import CircularProgress from '@mui/material/CircularProgress'
import MenuItem from '@mui/material/MenuItem'
import Pagination from '@mui/material/Pagination'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import type { AdminIngredientDto } from '../../api/types'
import { useNotify } from '../../components/notify/useNotify'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { plural } from '../../lib/plural'
import { useDictionary } from '../dictionaries/useDictionaries'
import { IngredientDialog } from '../moderation/IngredientDialog'
import { EMPTY_INGREDIENT } from '../moderation/ingredientErrors'
import { DeleteRecordDialog } from './DeleteRecordDialog'
import { RowActions } from './RowActions'
import { useDictionaryChanged } from './useDictionaryChanged'

/** Довідник інгредієнтів: від прапорців і алергенів залежать мітки дієт усіх рецептів. */
export function AdminIngredients() {
  const notify = useNotify()
  const onChanged = useDictionaryChanged()
  const categories = useDictionary('ingredient-categories').data ?? []
  const [text, setText] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<AdminIngredientDto | 'new' | null>(null)
  const [deleting, setDeleting] = useState<AdminIngredientDto | null>(null)
  const q = useDebouncedValue(text.trim(), 300)
  const { data, isPending, isError, error, isFetching } = useQuery({
    queryKey: ['admin', 'dictionaries', 'ingredients', q, categoryId, page],
    queryFn: () => adminApi.ingredients({ q, categoryId, page }),
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const pages = data ? Math.ceil(data.totalCount / data.pageSize) : 0

  return (
    <Stack spacing={2}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField
          label="Назва або синонім"
          type="search"
          size="small"
          value={text}
          onChange={(e) => {
            setText(e.target.value)
            setPage(1)
          }}
          sx={{ flex: 1, maxWidth: { sm: 360 } }}
        />
        <TextField
          select
          label="Категорія"
          size="small"
          value={categories.length > 0 ? categoryId : ''}
          onChange={(e) => {
            setCategoryId(e.target.value)
            setPage(1)
          }}
          sx={{ minWidth: 220 }}
          slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
        >
          <MenuItem value="">Усі</MenuItem>
          {categories.map((c) => (
            <MenuItem key={c.id} value={c.id}>
              {c.name}
            </MenuItem>
          ))}
        </TextField>
        <Button variant="contained" startIcon={<AddOutlined />} onClick={() => setEditing('new')} sx={{ alignSelf: { xs: 'flex-start', sm: 'center' } }}>
          Додати
        </Button>
      </Stack>
      {isPending && <CircularProgress aria-label="Завантаження інгредієнтів" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && (
        <Stack sx={{ opacity: isFetching ? 0.6 : 1 }}>
          <Typography variant="body2" color="textSecondary">
            {data.totalCount > 0 ? `Знайдено: ${data.totalCount}` : 'Нічого не знайдено.'}
          </Typography>
          {data.items.map((item) => (
            <IngredientRow
              key={item.id}
              item={item}
              category={categories.find((c) => c.id === item.categoryId)?.name}
              onEdit={() => setEditing(item)}
              onDelete={() => setDeleting(item)}
            />
          ))}
        </Stack>
      )}
      {pages > 1 && <Pagination count={pages} page={Math.min(page, pages)} onChange={(_, value) => setPage(value)} />}
      {editing && (
        <IngredientDialog
          title={editing === 'new' ? 'Новий інгредієнт' : 'Редагувати інгредієнт'}
          submitLabel="Зберегти"
          initial={editing === 'new' ? EMPTY_INGREDIENT : toInput(editing)}
          onClose={() => setEditing(null)}
          onSubmit={async (value) => {
            await adminApi.saveIngredient(editing === 'new' ? null : editing.id, value)
            notify(editing === 'new' ? 'Інгредієнт додано.' : 'Зміни збережено.', { severity: 'success' })
            onChanged()
          }}
        />
      )}
      {deleting && (
        <DeleteRecordDialog
          name={deleting.name}
          text="Повернути запис не можна."
          onDelete={() => adminApi.deleteIngredient(deleting.id)}
          onClose={() => setDeleting(null)}
        />
      )}
    </Stack>
  )
}

const toInput = ({ name, categoryId, isVegan, isVegetarian, isBasic, allergenIds, synonyms }: AdminIngredientDto) => ({
  name,
  categoryId: categoryId ?? '',
  isVegan,
  isVegetarian,
  isBasic,
  allergenIds,
  synonyms,
})

interface IngredientRowProps {
  item: AdminIngredientDto
  category?: string
  onEdit: () => void
  onDelete: () => void
}

function IngredientRow({ item, category, onEdit, onDelete }: IngredientRowProps) {
  const allergens = useDictionary('allergens').data ?? []
  const found = allergens.filter((a) => item.allergenIds.includes(a.id))
  return (
    <Stack direction="row" spacing={1} sx={{ py: 1.5, borderBottom: 1, borderColor: 'divider', alignItems: 'flex-start' }}>
      <Stack spacing={0.5} sx={{ flex: 1, minWidth: 0 }}>
        <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
          <Typography sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>{item.name}</Typography>
          {item.isVegan ? <Chip size="small" label="Веганський" /> : item.isVegetarian && <Chip size="small" label="Вегетаріанський" />}
          {item.isBasic && <Chip size="small" label="Базовий" />}
          {found.map((a) => (
            <Chip key={a.id} size="small" color="warning" variant="outlined" label={a.name} />
          ))}
        </Stack>
        <Typography variant="body2" color="textSecondary" sx={{ overflowWrap: 'anywhere' }}>
          {category ?? 'Без категорії'} · {item.recipesCount} {plural(item.recipesCount, ['рецепт', 'рецепти', 'рецептів'])}
          {item.synonyms.length > 0 && ` · ${item.synonyms.join(', ')}`}
        </Typography>
      </Stack>
      <Stack direction="row">
        <RowActions name={item.name} onEdit={onEdit} onDelete={onDelete} />
      </Stack>
    </Stack>
  )
}
