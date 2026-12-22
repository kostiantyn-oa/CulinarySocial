import { useState, type FormEvent } from 'react'
import CloseOutlined from '@mui/icons-material/CloseOutlined'
import PrintOutlined from '@mui/icons-material/PrintOutlined'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Checkbox from '@mui/material/Checkbox'
import CircularProgress from '@mui/material/CircularProgress'
import IconButton from '@mui/material/IconButton'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { getErrorMessage, getProblem } from '../api/problem'
import { shoppingListApi } from '../api/shoppingList'
import type { ShoppingListDto, ShoppingListItemDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useNotify } from '../components/notify/useNotify'
import { useAuth } from '../features/auth/useAuth'
import { formatAmount } from '../features/recipes/page/format'
import { plural } from '../lib/plural'

/** Список покупок: групи за категоріями, «куплено», власні пункти, друк. Суми рахує бекенд (Domain). */
export default function ShoppingListPage() {
  const { user } = useAuth()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const queryKey = ['shopping-list', user?.id ?? null]
  useDocumentTitle('Список покупок')

  const { data, isPending, isError, error } = useQuery({ queryKey, queryFn: shoppingListApi.get })
  const refresh = () => queryClient.invalidateQueries({ queryKey: ['shopping-list'] })

  /** Галочка й видалення — одразу на екрані (у магазині зв'язок буває повільний); при помилці — стан із сервера. */
  const change = async (next: (list: ShoppingListDto) => ShoppingListDto, action: () => Promise<unknown>) => {
    await queryClient.cancelQueries({ queryKey })
    queryClient.setQueryData<ShoppingListDto>(queryKey, (old) => (old ? next(old) : old))
    try {
      await action()
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
      void refresh()
    }
  }

  const mapItems = (list: ShoppingListDto, fn: (items: ShoppingListItemDto[]) => ShoppingListItemDto[]): ShoppingListDto => ({
    ...list,
    groups: list.groups.map((g) => ({ ...g, items: fn(g.items) })).filter((g) => g.items.length > 0),
  })

  const toggle = (item: ShoppingListItemDto) =>
    change(
      (list) => mapItems(list, (items) => items.map((i) => (i.id === item.id ? { ...i, isChecked: !item.isChecked } : i))),
      () => shoppingListApi.check(item.id, !item.isChecked),
    )

  const remove = async (item: ShoppingListItemDto) => {
    await change((list) => mapItems(list, (items) => items.filter((i) => i.id !== item.id)), () => shoppingListApi.remove(item.id))
    void refresh() // спорожнілий список очищує і перелік рецептів
  }

  const clearChecked = async () => {
    await change((list) => mapItems(list, (items) => items.filter((i) => !i.isChecked)), shoppingListApi.clearChecked)
    void refresh()
  }

  const items = data?.groups.flatMap((g) => g.items) ?? []
  const checkedCount = items.filter((i) => i.isChecked).length

  return (
    <Stack spacing={3} sx={{ maxWidth: 720, mx: 'auto' }}>
      <Stack direction="row" useFlexGap sx={{ alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 1.5 }}>
        <Typography variant="h4" component="h1">
          Список покупок
        </Typography>
        {items.length > 0 && (
          <Stack direction="row" spacing={1} sx={{ displayPrint: 'none' }}>
            <Button onClick={() => void clearChecked()} disabled={checkedCount === 0}>
              Очистити куплене
            </Button>
            <Button variant="outlined" startIcon={<PrintOutlined />} onClick={() => window.print()}>
              Друк
            </Button>
          </Stack>
        )}
      </Stack>

      <AddItemForm onAdded={refresh} />

      {isPending && <CircularProgress aria-label="Завантаження списку" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}

      {data && data.sources.length > 0 && (
        <Typography variant="body2" color="text.secondary">
          Складено з:{' '}
          {data.sources.map((s, index) => (
            <span key={s.recipeId}>
              {index > 0 && ', '}
              <Link component={RouterLink} to={`/recipes/${s.slug}`} underline="hover">
                {s.title}
              </Link>{' '}
              ({s.servings} {plural(s.servings, ['порція', 'порції', 'порцій'])})
            </span>
          ))}
        </Typography>
      )}

      {data && items.length === 0 && (
        <Stack spacing={2} sx={{ alignItems: 'center', textAlign: 'center', py: 4 }}>
          <Typography color="text.secondary">
            Список порожній. Натисніть «До списку покупок» на сторінці рецепта — інгредієнти додадуться самі, а однакові підсумуються.
          </Typography>
          <Button variant="contained" component={RouterLink} to="/recipes">
            Обрати рецепт
          </Button>
        </Stack>
      )}

      {items.length > 0 && (
        <Typography aria-live="polite" sx={{ displayPrint: 'none' }}>
          Куплено {checkedCount} з {items.length}
        </Typography>
      )}

      {data?.groups.map((group) => (
        // у друк іде лише те, що ще треба купити
        <Box key={group.category ?? 'other'} component="section" sx={{ breakInside: 'avoid', displayPrint: group.items.every((i) => i.isChecked) ? 'none' : 'block' }}>
          <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 700 }}>
            {group.category ?? 'Інше'}
          </Typography>
          <Box component="ul" sx={{ listStyle: 'none', p: 0, m: 0 }}>
            {group.items.map((item) => (
              <Box
                component="li"
                key={item.id}
                sx={{ display: 'flex', alignItems: 'center', gap: 1, borderBottom: 1, borderColor: 'divider', displayPrint: item.isChecked ? 'none' : 'flex' }}
              >
                <Box
                  component="label"
                  sx={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: 1,
                    flexGrow: 1,
                    minWidth: 0,
                    cursor: 'pointer',
                    textDecoration: item.isChecked ? 'line-through' : 'none',
                    color: item.isChecked ? 'text.disabled' : 'text.primary',
                  }}
                >
                  <Checkbox checked={item.isChecked} onChange={() => void toggle(item)} slotProps={{ input: { 'aria-label': `${item.name} ${quantityLabel(item)}`.trim() } }} />
                  <Box component="span" sx={{ flexGrow: 1, overflowWrap: 'anywhere' }}>
                    {item.name}
                  </Box>
                  <Box component="span" sx={{ whiteSpace: 'nowrap', fontWeight: 600 }}>
                    {item.amount === null ? (
                      <Typography component="span" variant="body2" color="text.secondary">
                        {quantityLabel(item)}
                      </Typography>
                    ) : (
                      quantityLabel(item)
                    )}
                  </Box>
                </Box>
                <IconButton size="small" onClick={() => void remove(item)} aria-label={`Прибрати: ${item.name}`} sx={{ displayPrint: 'none' }}>
                  <CloseOutlined fontSize="small" />
                </IconButton>
              </Box>
            ))}
          </Box>
        </Box>
      ))}
    </Stack>
  )
}

/** «700 г», «за смаком» або порожньо для власного пункту */
function quantityLabel(item: ShoppingListItemDto): string {
  if (item.amount === null) return item.isCustom ? '' : 'за смаком'
  return `${formatAmount(item.amount, item.unit?.abbreviation)} ${item.unit?.abbreviation ?? ''}`.trim()
}

function AddItemForm({ onAdded }: { onAdded: () => Promise<unknown> }) {
  const [text, setText] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!text.trim()) {
      setError('Напишіть, що купити.')
      return
    }
    setBusy(true)
    try {
      await shoppingListApi.addItem(text.trim())
      setText('')
      await onAdded()
    } catch (e) {
      setError(getProblem(e)?.errors?.text?.[0] ?? getErrorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Stack component="form" direction="row" spacing={1} onSubmit={(e) => void submit(e)} noValidate sx={{ alignItems: 'flex-start', displayPrint: 'none' }}>
      <TextField
        size="small"
        fullWidth
        label="Додати свій пункт"
        placeholder="Серветки, хліб 2 шт."
        value={text}
        onChange={(e) => {
          setText(e.target.value)
          setError(null)
        }}
        error={Boolean(error)}
        helperText={error}
        slotProps={{ htmlInput: { maxLength: 200 } }}
      />
      <Button type="submit" variant="contained" disabled={busy}>
        Додати
      </Button>
    </Stack>
  )
}
