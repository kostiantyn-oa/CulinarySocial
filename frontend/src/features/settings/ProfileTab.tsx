import { useState } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Grid from '@mui/material/Grid'
import InputAdornment from '@mui/material/InputAdornment'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { meApi } from '../../api/me'
import { applyFieldErrors, getErrorMessage, getProblem } from '../../api/problem'
import type { ChefSpecialization, MediaRef, MyProfileDto, SocialLinkType } from '../../api/types'
import { muiField } from '../../components/form/muiField'
import { useNotify } from '../../components/notify/useNotify'
import { useAuth } from '../auth/useAuth'
import { SpecializationPicker } from '../chefs/SpecializationPicker'
import { ImageUpload } from '../media/ImageUpload'
import { SOCIAL_LINKS } from './socialLinks'

interface ProfileForm {
  displayName: string
  userName: string
  bio: string
  city: string
  avatar: MediaRef | null
  links: Record<SocialLinkType, string>
  specializations: ChefSpecialization[]
  experience: string
  workplace: string
}

const BIO_MAX = 500

const toForm = (p: MyProfileDto): ProfileForm => ({
  displayName: p.displayName,
  userName: p.userName,
  bio: p.bio ?? '',
  city: p.city ?? '',
  avatar: p.avatar,
  specializations: p.chef?.specializations ?? [],
  experience: p.chef?.experience ?? '',
  workplace: p.chef?.workplace ?? '',
  links: Object.fromEntries(SOCIAL_LINKS.map(({ type }) => [type, p.socialLinks.find((l) => l.type === type)?.url ?? ''])) as Record<SocialLinkType, string>,
})

export function ProfileTab() {
  const { data, isPending, isError, error } = useQuery({ queryKey: ['me', 'profile'], queryFn: meApi.profile })
  if (isPending) return <CircularProgress aria-label="Завантаження" />
  if (isError) return <Alert severity="error">{getErrorMessage(error)}</Alert>
  return <ProfileForm initial={data} />
}

function ProfileForm({ initial }: { initial: MyProfileDto }) {
  const queryClient = useQueryClient()
  const { reloadUser } = useAuth()
  const notify = useNotify()
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    control,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting, isDirty },
  } = useForm<ProfileForm>({ defaultValues: toForm(initial) })
  const bio = useWatch({ control, name: 'bio' })

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    // надсилаємо лише заповнені посилання; індекс у помилці сервера → тип соцмережі
    const sentLinks = SOCIAL_LINKS.map(({ type }) => ({ type, url: values.links[type].trim() })).filter((l) => l.url)
    try {
      const saved = await meApi.updateProfile({
        displayName: values.displayName,
        userName: values.userName,
        bio: values.bio.trim() || null,
        city: values.city.trim() || null,
        avatarId: values.avatar?.id ?? null,
        socialLinks: sentLinks,
        chef: initial.chef
          ? {
              specializations: values.specializations,
              experience: values.experience.trim() || null,
              workplace: values.workplace.trim() || null,
            }
          : null,
      })
      queryClient.setQueryData(['me', 'profile'], saved)
      void queryClient.invalidateQueries({ queryKey: ['users'] })
      void queryClient.invalidateQueries({ queryKey: ['chefs'] })
      reset(toForm(saved))
      await reloadUser() // ім'я й аватар у шапці
      notify('Профіль збережено.', { severity: 'success' })
    } catch (e) {
      const serverErrors = getProblem(e)?.errors ?? {}
      let linkErrors = false
      sentLinks.forEach((link, i) => {
        const message = serverErrors[`socialLinks[${i}].url`]?.[0]
        if (message) {
          setError(`links.${link.type}`, { type: 'server', message })
          linkErrors = true
        }
      })
      for (const field of ['specializations', 'experience', 'workplace'] as const) {
        const message = serverErrors[`chef.${field}`]?.[0]
        if (message) {
          setError(field, { type: 'server', message })
          linkErrors = true
        }
      }
      const fieldErrors = applyFieldErrors(e, setError, ['displayName', 'userName', 'bio', 'city'])
      if (serverErrors.avatarId?.[0]) setFormError(serverErrors.avatarId[0])
      else if (!fieldErrors && !linkErrors) setFormError(getErrorMessage(e))
    }
  })

  return (
    <Stack component="form" spacing={3} onSubmit={onSubmit} noValidate sx={{ maxWidth: 720 }}>
      {formError && <Alert severity="error">{formError}</Alert>}

      <Controller
        control={control}
        name="avatar"
        render={({ field }) => <ImageUpload label="Аватар" value={field.value} onChange={field.onChange} deleteOnRemove={false} compact />}
      />

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 6 }}>
          <TextField label="Ім'я" required fullWidth {...muiField(register('displayName'), errors.displayName)} slotProps={{ htmlInput: { maxLength: 100 } }} />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <TextField
            label="Username"
            required
            fullWidth
            {...muiField(register('userName'), errors.userName)}
            helperText={errors.userName?.message ?? 'Адреса профілю: /u/username'}
            slotProps={{ input: { startAdornment: <InputAdornment position="start">@</InputAdornment> }, htmlInput: { maxLength: 30 } }}
          />
        </Grid>
        <Grid size={12}>
          <TextField
            label="Про себе"
            fullWidth
            multiline
            minRows={3}
            {...muiField(register('bio'), errors.bio)}
            helperText={errors.bio?.message ?? `${bio.length}/${BIO_MAX}`}
            slotProps={{ htmlInput: { maxLength: BIO_MAX } }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 6 }}>
          <TextField label="Місто" fullWidth {...muiField(register('city'), errors.city)} slotProps={{ htmlInput: { maxLength: 100 } }} />
        </Grid>
      </Grid>

      {initial.chef && (
        <Stack spacing={2}>
          <Typography variant="subtitle1">Профіль кухаря</Typography>
          <Controller
            control={control}
            name="specializations"
            render={({ field, fieldState }) => <SpecializationPicker value={field.value} onChange={field.onChange} error={fieldState.error?.message} />}
          />
          <Grid container spacing={2}>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="Місце роботи"
                placeholder="Ресторан «Полтава», Київ"
                fullWidth
                {...muiField(register('workplace'), errors.workplace)}
                slotProps={{ htmlInput: { maxLength: 150 } }}
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="Досвід"
                placeholder="12 років, з них 5 — шеф-кухар"
                fullWidth
                {...muiField(register('experience'), errors.experience)}
                slotProps={{ htmlInput: { maxLength: 200 } }}
              />
            </Grid>
          </Grid>
        </Stack>
      )}

      <Box>
        <Typography variant="subtitle1" gutterBottom>
          Соцмережі
        </Typography>
        <Grid container spacing={2}>
          {SOCIAL_LINKS.map(({ type, label, placeholder }) => (
            <Grid key={type} size={{ xs: 12, sm: 6 }}>
              <TextField
                label={label}
                placeholder={placeholder}
                fullWidth
                size="small"
                type="url"
                {...muiField(register(`links.${type}`), errors.links?.[type])}
                slotProps={{ htmlInput: { maxLength: 300 } }}
              />
            </Grid>
          ))}
        </Grid>
      </Box>

      <Box>
        <Button type="submit" variant="contained" disabled={isSubmitting || !isDirty}>
          {isSubmitting ? 'Збереження…' : 'Зберегти профіль'}
        </Button>
      </Box>
    </Stack>
  )
}
