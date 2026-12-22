import Alert from '@mui/material/Alert'
import { getErrorMessage, getProblem } from '../../api/problem'
import { formatTime } from './assistantLabels'

/** Помилка помічника: ліміт — це не збій, тому показуємо спокійно й кажемо, коли він оновиться. */
export function AssistantError({ error }: { error: unknown }) {
  const problem = getProblem(error)
  const isLimit = problem?.status === 429
  return (
    <Alert severity={isLimit ? 'info' : 'warning'}>
      {getErrorMessage(error)}
      {problem?.availableAt && ` Ліміт оновиться о ${formatTime(problem.availableAt)}.`}
    </Alert>
  )
}
