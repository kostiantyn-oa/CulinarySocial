import { useState } from 'react'
import AddOutlined from '@mui/icons-material/AddOutlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { useQuery } from '@tanstack/react-query'
import { adminApi } from '../../api/admin'
import { getErrorMessage } from '../../api/problem'
import type { AdminDictionaryItemDto, AdminDictionaryType } from '../../api/types'
import { UNIT_GROUPS } from './adminLabels'
import { DeleteRecordDialog } from './DeleteRecordDialog'
import { DictionaryItemDialog } from './DictionaryItemDialog'
import { RowActions } from './RowActions'

/** На телефоні порядок не вміщається; його видно у формі редагування */
const WIDE_ONLY = { display: { xs: 'none', sm: 'table-cell' } }

/** Простий довідник: назва, порядок, скільки разів використано. */
export function DictionaryTable({ type }: { type: AdminDictionaryType }) {
  const { data, isPending, isError, error } = useQuery({ queryKey: ['admin', 'dictionaries', type], queryFn: () => adminApi.dictionary(type), staleTime: 0 })
  const [editing, setEditing] = useState<AdminDictionaryItemDto | 'new' | null>(null)
  const [deleting, setDeleting] = useState<AdminDictionaryItemDto | null>(null)
  const isUnits = type === 'units'

  return (
    <Stack spacing={2}>
      <Button variant="contained" startIcon={<AddOutlined />} onClick={() => setEditing('new')} sx={{ alignSelf: 'flex-start' }}>
        Додати
      </Button>
      {isPending && <CircularProgress aria-label="Завантаження довідника" />}
      {isError && <Alert severity="error">{getErrorMessage(error)}</Alert>}
      {data && (
        <TableContainer sx={{ border: 1, borderColor: 'divider', borderRadius: 1, '& .MuiTableCell-root': { px: { xs: 1, sm: 2 } } }}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Назва</TableCell>
                <TableCell align="right" sx={WIDE_ONLY}>
                  Порядок
                </TableCell>
                <TableCell align="right">Вжито</TableCell>
                <TableCell />
              </TableRow>
            </TableHead>
            <TableBody>
              {data.map((item) => (
                <TableRow key={item.id}>
                  <TableCell sx={{ overflowWrap: 'anywhere' }}>
                    {item.name}
                    {isUnits && (
                      <Typography variant="body2" color="textSecondary">
                        {describeUnit(item)}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell align="right" sx={WIDE_ONLY}>
                    {item.sortOrder}
                  </TableCell>
                  <TableCell align="right">{item.usageCount}</TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    <RowActions name={item.name} onEdit={() => setEditing(item)} onDelete={() => setDeleting(item)} />
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
      {editing && <DictionaryItemDialog type={type} item={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
      {deleting && (
        <DeleteRecordDialog
          name={deleting.name}
          // теги можна видалити й використані, решту сервер не дасть
          text={type === 'tags' && deleting.usageCount > 0 ? `Тег зникне з усіх записів, де він є: ${deleting.usageCount}.` : 'Повернути запис не можна.'}
          onDelete={() => adminApi.deleteItem(type, deleting.id)}
          onClose={() => setDeleting(null)}
        />
      )}
    </Stack>
  )
}

/** «ст. л. · 15 мл»; для штук і пучків перерахунку немає */
function describeUnit({ abbreviation, group, factorToBase }: AdminDictionaryItemDto) {
  const base = group && UNIT_GROUPS[group].base
  return base && abbreviation !== base ? `${abbreviation} · ${factorToBase?.toLocaleString('uk-UA')} ${base}` : abbreviation
}
