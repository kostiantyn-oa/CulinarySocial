import { useEffect, useRef, useState } from 'react'
import type { Editor } from 'tinymce'
import type { MediaRef, RecipeCardDto } from '../../../api/types'
import RichTextEditor from '../../recipes/editor/RichTextEditor'
import type { Embed } from '../embeds'
import { EMBED_STYLE, insertEmbed, setupArticle, updateCaption, type EmbedPreview, type InsertDialog } from './articleSetup'
import { CaptionDialog } from './CaptionDialog'
import { PhotoDialog } from './PhotoDialog'
import { RecipePickerDialog } from './RecipePickerDialog'
import { VideoDialog } from './VideoDialog'

interface ArticleEditorProps {
  value: string
  onChange: (html: string) => void
  onBlur: () => void
  /** Фото й рецепти, які вже є в тексті, — для попереднього вигляду міток */
  images: MediaRef[]
  recipes: RecipeCardDto[]
}

const photoLabel = (caption: string | null) => (caption ? `Фото: ${caption}` : 'Фото')

/** Редактор статті: TinyMCE з рецептів + кнопки «Фото», «Відео», «Рецепт». */
export default function ArticleEditor({ value, onChange, onBlur, images, recipes }: ArticleEditorProps) {
  const editorRef = useRef<Editor | null>(null)
  const [dialog, setDialog] = useState<InsertDialog | null>(null)
  const [photo, setPhoto] = useState<HTMLElement | null>(null) // фото, підпис якого змінюють

  // Довідник для попереднього вигляду: з сервера + щойно вставлене
  const [initial] = useState(() => ({
    images: new Map(images.map((i) => [i.id, i])),
    recipes: new Map(recipes.map((r) => [r.id, r])),
  }))
  const known = useRef(initial)
  useEffect(() => {
    images.forEach((i) => known.current.images.set(i.id, i))
    recipes.forEach((r) => known.current.recipes.set(r.id, r))
  }, [images, recipes])

  const preview = (embed: Embed): EmbedPreview => {
    if (embed.kind === 'youtube') return { label: `▶ Відео YouTube (${embed.id})` }
    if (embed.kind === 'image') return { label: photoLabel(embed.caption), imageUrl: known.current.images.get(embed.id)?.url }
    const recipe = known.current.recipes.get(embed.id)
    return { label: recipe ? `🍽 Рецепт: ${recipe.title}` : '🍽 Рецепт недоступний (видалений або прихований)' }
  }

  const insert = (embed: Embed) => {
    setDialog(null)
    if (editorRef.current) insertEmbed(editorRef.current, embed, preview(embed))
  }

  return (
    <>
      <RichTextEditor
        value={value}
        onChange={onChange}
        onBlur={onBlur}
        height={620}
        placeholder="Розкажіть історію, поділіться технікою чи секретом…"
        extraToolbar="embedphoto embedvideo embedrecipe"
        extraStyle={EMBED_STYLE}
        setup={(editor) => {
          editorRef.current = editor
          setupArticle(editor, { openDialog: setDialog, editCaption: setPhoto, preview })
        }}
      />

      {dialog === 'image' && (
        <PhotoDialog
          onClose={() => setDialog(null)}
          onInsert={(uploaded, text) => {
            known.current.images.set(uploaded.id, uploaded)
            insert({ kind: 'image', id: uploaded.id, caption: text || null })
          }}
        />
      )}
      {dialog === 'youtube' && <VideoDialog onClose={() => setDialog(null)} onInsert={(id) => insert({ kind: 'youtube', id, caption: null })} />}
      {dialog === 'recipe' && (
        <RecipePickerDialog
          onClose={() => setDialog(null)}
          onPick={(recipe) => {
            known.current.recipes.set(recipe.id, recipe)
            insert({ kind: 'recipe', id: recipe.id, caption: null })
          }}
        />
      )}
      {photo && (
        <CaptionDialog
          initial={photo.getAttribute('data-caption') ?? ''}
          onClose={() => setPhoto(null)}
          onSave={(text) => {
            setPhoto(null)
            if (editorRef.current) updateCaption(editorRef.current, photo, text, photoLabel(text || null))
          }}
        />
      )}
    </>
  )
}
