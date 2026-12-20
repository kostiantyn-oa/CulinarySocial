import { lazy, Suspense } from 'react'
import Skeleton from '@mui/material/Skeleton'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Controller, useFormContext } from 'react-hook-form'
import type { RecipeFormValues } from './formModel'
import { SectionCard } from './SectionCard'

// TinyMCE важить кілька сотень КБ — вантажимо окремим файлом, коли секція вже на екрані
const RichTextEditor = lazy(() => import('./RichTextEditor'))

const FIELDS = [
  { name: 'tipsHtml', label: 'Авторські фішки та поради', placeholder: 'Що важливо, щоб усе вдалося? Чим можна замінити?' },
  { name: 'storyHtml', label: 'Історія рецепта (необов\'язково)', placeholder: 'Звідки цей рецепт, з чим він у вас пов\'язаний…' },
] as const

export function TextsSection() {
  const { control } = useFormContext<RecipeFormValues>()

  return (
    <SectionCard title="Тексти">
      {FIELDS.map(({ name, label, placeholder }) => (
        <Controller
          key={name}
          control={control}
          name={name}
          render={({ field, fieldState }) => (
            <Stack spacing={1}>
              <Typography variant="subtitle2" component="label">
                {label}
              </Typography>
              <Suspense fallback={<Skeleton variant="rounded" height={280} />}>
                <RichTextEditor value={field.value} onChange={field.onChange} onBlur={field.onBlur} placeholder={placeholder} />
              </Suspense>
              {fieldState.error && (
                <Typography variant="caption" color="error">
                  {fieldState.error.message}
                </Typography>
              )}
            </Stack>
          )}
        />
      ))}
    </SectionCard>
  )
}
