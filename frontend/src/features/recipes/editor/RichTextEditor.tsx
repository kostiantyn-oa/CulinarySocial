import { useState } from 'react'
import { Editor } from '@tinymce/tinymce-react'
import { useTheme } from '@mui/material/styles'
import type { Editor as TinyMceEditor } from 'tinymce'
// TinyMCE self-hosted: ядро — першим (React-компонент очікує глобальний tinymce)
import 'tinymce/tinymce'
import 'tinymce/models/dom/model'
import 'tinymce/themes/silver'
import 'tinymce/icons/default'
import 'tinymce/skins/ui/oxide/skin'
import 'tinymce/skins/ui/oxide/content'
import 'tinymce/skins/ui/oxide-dark/skin'
import 'tinymce/skins/ui/oxide-dark/content'
import 'tinymce/skins/content/default/content'
import 'tinymce/skins/content/dark/content'
import 'tinymce/plugins/autolink'
import 'tinymce/plugins/link'
import 'tinymce/plugins/lists'
import 'tinymce-i18n/langs8/uk'

interface RichTextEditorProps {
  value: string
  onChange: (html: string) => void
  onBlur?: () => void
  height?: number
  placeholder?: string
  /** Додаткові кнопки панелі (блог: фото, відео, рецепт) і їхня логіка */
  extraToolbar?: string
  extraStyle?: string
  setup?: (editor: TinyMceEditor) => void
}

/**
 * TinyMCE (GPL-збірка, licenseKey 'gpl'). Панель інструментів — лише те, що пропускає
 * HtmlSanitizer на бекенді: форматування, заголовки, списки, цитата, посилання, колір.
 * Тегів img та iframe немає: фото рецепта — у галереї та кроках, а в блозі — мітками (див. features/blog/editor).
 */
// TinyMCE форматує HTML по-своєму (переноси між тегами) — це не зміна користувача
const normalize = (html: string) => html.replace(/>\s+</g, '><').trim()

export default function RichTextEditor({ value, onChange, onBlur, height = 280, placeholder, extraToolbar, extraStyle = '', setup }: RichTextEditorProps) {
  const theme = useTheme()
  const dark = theme.palette.mode === 'dark'
  // Вміст передаємо лише під час ініціалізації (і заново — після зміни теми). Якби value був керованим,
  // TinyMCE перезаписував би текст після найменшої розбіжності у форматуванні HTML — і губив виділення.
  const [initial, setInitial] = useState({ dark, html: value })
  if (initial.dark !== dark) setInitial({ dark, html: value })

  const sync = (html: string) => {
    if (normalize(html) !== normalize(value)) onChange(html)
  }

  return (
    <Editor
      key={dark ? 'dark' : 'light'} // скін змінюється лише при новій ініціалізації
      licenseKey="gpl"
      initialValue={initial.html}
      onEditorChange={(html) => sync(html)}
      // текст, вставлений без натискань клавіш (автозаміна, мобільна клавіатура), теж має потрапити у форму
      onInput={(_, editor) => sync(editor.getContent())}
      onBlur={onBlur}
      init={{
        language: 'uk',
        height,
        menubar: false,
        statusbar: false,
        promotion: false,
        branding: false,
        skin: dark ? 'oxide-dark' : 'oxide',
        content_css: dark ? 'dark' : 'default',
        content_style: `body { font-family: ${theme.typography.fontFamily}; font-size: 16px; line-height: 1.6 } ${extraStyle}`,
        placeholder,
        plugins: 'autolink link lists',
        setup,
        toolbar: `${extraToolbar ? `${extraToolbar} | ` : ''}blocks | bold italic underline strikethrough | forecolor backcolor | bullist numlist blockquote | alignleft aligncenter alignright | link | removeformat`,
        block_formats: 'Абзац=p; Заголовок 2=h2; Заголовок 3=h3; Заголовок 4=h4',
        link_default_target: '_blank',
        link_assume_external_targets: 'https',
        invalid_elements: 'img,iframe,script,style',
        paste_data_images: false,
        paste_block_drop: true,
      }}
    />
  )
}
