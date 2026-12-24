import { useState } from 'react'
import FormControlLabel from '@mui/material/FormControlLabel'
import Switch from '@mui/material/Switch'
import Typography from '@mui/material/Typography'
import { useQueryClient } from '@tanstack/react-query'
import { getErrorMessage } from '../../../api/problem'
import { recipesApi } from '../../../api/recipes'
import type { RecipeEditorDto } from '../../../api/types'
import { useNotify } from '../../../components/notify/useNotify'
import { useAuth } from '../../auth/useAuth'
import { hasRole } from '../../auth/useCurrentUser'

const MAX = 5

/** Перемикач «Фірмовий» із лічильником — лише кухарям і лише для опублікованого рецепта. */
export function SignatureToggle({ server, onChange }: { server: RecipeEditorDto; onChange: (server: RecipeEditorDto) => void }) {
  const { user } = useAuth()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const [busy, setBusy] = useState(false)
  if (!hasRole(user, 'Chef')) return null

  const full = !server.isSignature && server.signatureCount >= MAX

  const toggle = async (isSignature: boolean) => {
    setBusy(true)
    try {
      const state = await recipesApi.setSignature(server.id, isSignature)
      onChange({ ...server, isSignature: state.isSignature, signatureCount: state.count })
      void queryClient.invalidateQueries({ queryKey: ['home'], refetchType: 'none' })
      notify(state.isSignature ? 'Рецепт став фірмовим: він закріплений угорі вашого профілю.' : 'Позначку «Фірмовий» знято.', { severity: 'success' })
    } catch (e) {
      notify(getErrorMessage(e), { severity: 'error' })
    } finally {
      setBusy(false)
    }
  }

  return (
    <div>
      <FormControlLabel
        control={<Switch checked={server.isSignature} disabled={busy || full} onChange={(e) => void toggle(e.target.checked)} />}
        label="Фірмовий рецепт"
      />
      <Typography variant="caption" color="textSecondary" component="p">
        {full
          ? `Уже є ${MAX} фірмових рецептів. Зніміть позначку з іншого, щоб додати цей.`
          : `Фірмових: ${server.signatureCount} із ${MAX}. Їх видно вгорі профілю та на головній.`}
      </Typography>
    </div>
  )
}
