import type { AstNode, Editor } from 'tinymce'
import type { Embed, EmbedKind } from '../embeds'

export type InsertDialog = EmbedKind

/** Що показати в редакторі замість мітки: назва рецепта, фото */
export interface EmbedPreview {
  label: string
  imageUrl?: string
}

export interface ArticleEditorHooks {
  openDialog: (dialog: InsertDialog) => void
  /** Елемент запам'ятовуємо одразу: коли фокус перейде у вікно, TinyMCE зніме виділення */
  editCaption: (photo: HTMLElement) => void
  preview: (embed: Embed) => EmbedPreview
}

const LABEL_ATTRIBUTE = 'data-label'

/** Виділена мітка. TinyMCE тримає поза екраном її копію для буфера обміну, тож шукаємо саме оригінал. */
const selectedEmbed = (editor: Editor) => editor.getBody().querySelector<HTMLElement>('[data-embed][data-mce-selected]')

/** Вигляд міток усередині редактора: блок із фото й підписом, який не можна зіпсувати друком. */
export const EMBED_STYLE = `
  [data-embed] {
    margin: 1em 0; padding: 12px 16px; border: 1px dashed #8a8a8a; border-radius: 6px; cursor: default;
    background-repeat: no-repeat; background-position: center; background-size: cover; min-height: 24px;
  }
  [data-embed]::before { content: attr(${LABEL_ATTRIBUTE}); font-size: 15px; }
  [data-embed="image"] { min-height: 220px; background-size: contain; position: relative; }
  [data-embed="image"]::before { position: absolute; left: 8px; bottom: 8px; padding: 2px 8px; border-radius: 4px; background: rgba(0, 0, 0, .65); color: #fff; }
`

const readNode = (node: AstNode): Embed => ({
  kind: (node.attr('data-embed') ?? 'recipe') as EmbedKind,
  id: node.attr('data-id') ?? '',
  caption: node.attr('data-caption') ?? null,
})

/**
 * Мітки <div data-embed> у TinyMCE. У вмісті, який зберігається, — порожній div; під час розбору
 * фільтр додає йому contenteditable="false", підпис і фото, а під час серіалізації прибирає їх.
 */
export function setupArticle(editor: Editor, hooks: ArticleEditorHooks) {
  const decoration = (embed: Embed) => {
    const { label, imageUrl } = hooks.preview(embed)
    return { label, style: imageUrl ? `background-image: url('${encodeURI(imageUrl)}')` : null }
  }

  editor.on('PreInit', () => {
    editor.parser.addAttributeFilter('data-embed', (nodes) => {
      for (const node of nodes) {
        const { label, style } = decoration(readNode(node))
        node.empty()
        node.attr({ contenteditable: 'false', [LABEL_ATTRIBUTE]: label, style })
      }
    })
    editor.serializer.addAttributeFilter('data-embed', (nodes) => {
      for (const node of nodes) {
        node.empty()
        for (const name of ['contenteditable', LABEL_ATTRIBUTE, 'style', 'class']) node.attr(name, null)
      }
    })
  })

  editor.ui.registry.addButton('embedphoto', { icon: 'image', text: 'Фото', onAction: () => hooks.openDialog('image') })
  editor.ui.registry.addButton('embedvideo', { icon: 'embed', text: 'Відео', onAction: () => hooks.openDialog('youtube') })
  editor.ui.registry.addButton('embedrecipe', { icon: 'template', text: 'Рецепт', onAction: () => hooks.openDialog('recipe') })

  editor.ui.registry.addButton('embedcaption', {
    text: 'Підпис',
    onAction: () => {
      const photo = selectedEmbed(editor)
      if (photo) hooks.editCaption(photo)
    },
  })
  editor.ui.registry.addButton('embedremove', {
    icon: 'remove',
    tooltip: 'Прибрати',
    onAction: () => editor.execCommand('Delete'), // виділення й курсор TinyMCE впорядкує сам
  })
  for (const kind of ['image', 'recipe', 'youtube']) {
    editor.ui.registry.addContextToolbar(`embed-${kind}`, {
      predicate: (node) => node.nodeType === Node.ELEMENT_NODE && (node as Element).getAttribute('data-embed') === kind,
      items: kind === 'image' ? 'embedcaption embedremove' : 'embedremove',
      position: 'node',
    })
  }
}

/** Вставляє мітку окремим блоком після абзацу з курсором (порожній абзац замінює). */
export function insertEmbed(editor: Editor, embed: Embed, preview: EmbedPreview) {
  editor.focus()
  editor.undoManager.transact(() => {
    const body = editor.getBody()
    let block: Element | null = editor.selection.getNode()
    while (block && block !== body && block.parentElement !== body) block = block.parentElement
    if (block === body) block = body.lastElementChild

    const element = editor.dom.create('div', {
      'data-embed': embed.kind,
      'data-id': embed.id,
      'data-caption': embed.caption,
      [LABEL_ATTRIBUTE]: preview.label,
      contenteditable: 'false',
      style: preview.imageUrl ? `background-image: url('${encodeURI(preview.imageUrl)}')` : null,
    })
    if (block) editor.dom.insertAfter(element, block)
    else body.append(element)
    if (block && block.nodeName === 'P' && editor.dom.isEmpty(block)) editor.dom.remove(block)

    // після мітки завжди є абзац — інакше нікуди поставити курсор
    let next = element.nextElementSibling
    if (!next || next.hasAttribute('data-embed')) {
      next = editor.dom.create('p', {}, '<br>')
      editor.dom.insertAfter(next, element)
    }
    editor.selection.setCursorLocation(next, 0)
  })
  editor.selection.scrollIntoView()
  editor.nodeChanged()
}

export function updateCaption(editor: Editor, photo: HTMLElement, caption: string, label: string) {
  editor.undoManager.transact(() => {
    editor.dom.setAttribs(photo, { 'data-caption': caption || null, [LABEL_ATTRIBUTE]: label })
  })
  editor.nodeChanged()
}
