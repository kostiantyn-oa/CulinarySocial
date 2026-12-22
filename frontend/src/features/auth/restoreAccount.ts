import { getProblem } from '../../api/problem'

/** Якщо вхід повернув «акаунт видалено, але можна відновити» — дата, до якої можна; інакше null. */
export function getRestoreUntil(error: unknown): string | null {
  const problem = getProblem(error)
  return problem?.status === 409 && problem.code === 'account_deactivated' && problem.restoreUntil ? problem.restoreUntil : null
}
