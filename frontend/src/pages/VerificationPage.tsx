import { useEffect, type ReactNode } from 'react'
import CheckCircleOutlined from '@mui/icons-material/CheckCircleOutlined'
import RadioButtonUnchecked from '@mui/icons-material/RadioButtonUnchecked'
import Alert from '@mui/material/Alert'
import AlertTitle from '@mui/material/AlertTitle'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink } from 'react-router-dom'
import { verificationApi } from '../api/chefs'
import { refreshSession } from '../api/client'
import { getErrorMessage } from '../api/problem'
import type { EligibilityDto } from '../api/types'
import { useDocumentTitle } from '../app/useDocumentTitle'
import { useNotify } from '../components/notify/useNotify'
import { useAuth } from '../features/auth/useAuth'
import { hasRole } from '../features/auth/useCurrentUser'
import { VerificationForm } from '../features/chefs/VerificationForm'
import { formatDate } from '../lib/date'

const KEY = ['verification'] as const

/** /verification — умови, форма заявки, статус і коментар модератора. */
export default function VerificationPage() {
  useDocumentTitle('Стати кухарем')
  const { user, reloadUser } = useAuth()
  const notify = useNotify()
  const queryClient = useQueryClient()
  const eligibility = useQuery({ queryKey: [...KEY, 'eligibility'], queryFn: verificationApi.eligibility, staleTime: 0 })
  const mine = useQuery({ queryKey: [...KEY, 'mine'], queryFn: verificationApi.mine, staleTime: 0 })

  // Заявку схвалили, а токен ще старий: оновлюємо сесію, щоб меню й сторінки кухаря відкрилися одразу
  const approvedNow = eligibility.data?.isChef === true && !hasRole(user, 'Chef')
  useEffect(() => {
    if (approvedNow) void refreshSession().then(reloadUser).catch(() => undefined)
  }, [approvedNow, reloadUser])

  if (eligibility.isPending || mine.isPending) return <CircularProgress aria-label="Завантаження" />
  const error = eligibility.error ?? mine.error
  if (error || !eligibility.data) return <Alert severity="error">{getErrorMessage(error)}</Alert>

  const e = eligibility.data
  const request = mine.data

  return (
    <Stack spacing={3} sx={{ maxWidth: 720 }}>
      <div>
        <Typography variant="h4" component="h1" gutterBottom>
          Стати кухарем
        </Typography>
        <Typography color="textSecondary">
          Верифікований кухар отримує бейдж біля імені, може вести блог, складати сети меню, позначати до 5 рецептів фірмовими та бачить статистику в Студії.
        </Typography>
      </div>

      {e.isChef ? (
        <Alert
          severity="success"
          action={
            <Button color="inherit" size="small" component={RouterLink} to="/settings">
              Заповнити профіль
            </Button>
          }
        >
          <AlertTitle>Ви верифікований кухар</AlertTitle>
          Вкажіть спеціалізацію, досвід і місце роботи — за ними вас знайдуть на сторінці «Кухарі».
          {request?.moderatorComment && <> Коментар модератора: {request.moderatorComment}</>}
        </Alert>
      ) : request?.status === 'Pending' ? (
        <Alert severity="info">
          <AlertTitle>Заявка на розгляді</AlertTitle>
          Надіслано {formatDate(request.createdAt)}. Рішення й коментар модератора з'являться на цій сторінці.
        </Alert>
      ) : (
        <>
          {request?.status === 'Rejected' && (
            <Alert severity="warning">
              <AlertTitle>Заявку відхилено{request.reviewedAt ? ` ${formatDate(request.reviewedAt)}` : ''}</AlertTitle>
              Коментар модератора: {request.moderatorComment}
              {e.retryAt && <> Нову заявку можна подати з {formatDate(e.retryAt)}.</>}
            </Alert>
          )}
          <Conditions eligibility={e} />
          {e.canApply && (
            <VerificationForm
              onSubmitted={(saved) => {
                queryClient.setQueryData([...KEY, 'mine'], saved)
                void queryClient.invalidateQueries({ queryKey: [...KEY, 'eligibility'] })
                notify('Заявку надіслано.', { severity: 'success' })
              }}
            />
          )}
        </>
      )}
    </Stack>
  )
}

function Conditions({ eligibility: e }: { eligibility: EligibilityDto }) {
  return (
    <Stack component="section" spacing={1}>
      <Typography variant="h6" component="h2">
        Умови
      </Typography>
      <Condition done={e.emailConfirmed}>
        Підтверджений email{!e.emailConfirmed && ' — лист можна надіслати повторно з банера вгорі сторінки'}
      </Condition>
      <Condition done={e.publishedRecipes >= e.requiredRecipes}>
        Щонайменше {e.requiredRecipes} опубліковані рецепти: у вас {e.publishedRecipes}
        {e.publishedRecipes < e.requiredRecipes && (
          <>
            {' — '}
            <Link component={RouterLink} to="/recipes/new">
              створити рецепт
            </Link>
          </>
        )}
      </Condition>
    </Stack>
  )
}

function Condition({ done, children }: { done: boolean; children: ReactNode }) {
  return (
    <Stack direction="row" spacing={1} sx={{ alignItems: 'flex-start' }}>
      {done ? <CheckCircleOutlined color="success" titleAccess="Виконано" /> : <RadioButtonUnchecked color="disabled" titleAccess="Не виконано" />}
      <Typography component="div">{children}</Typography>
    </Stack>
  )
}
