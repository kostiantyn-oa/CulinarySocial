/**
 * Вбудовані елементи поста. У HTML зберігається лише мітка <div data-embed="recipe" data-id="…"></div>;
 * картку рецепта, фото й відео за нею малює сам сайт.
 */
export type EmbedKind = 'recipe' | 'image' | 'youtube'

export interface Embed {
  kind: EmbedKind
  id: string
  caption: string | null
}

export type ArticlePart = { type: 'html'; html: string } | { type: 'embed'; embed: Embed }

const isKind = (value: string | null): value is EmbedKind => value === 'recipe' || value === 'image' || value === 'youtube'

export function readEmbed(element: Element): Embed | null {
  const kind = element.getAttribute('data-embed')
  const id = element.getAttribute('data-id')
  return isKind(kind) && id ? { kind, id, caption: element.getAttribute('data-caption') } : null
}

/** Розрізає статтю на шматки тексту й вбудовані елементи (у порядку появи). */
export function splitArticle(html: string): ArticlePart[] {
  const body = new DOMParser().parseFromString(html, 'text/html').body
  const parts: ArticlePart[] = []
  let text = ''
  const flush = () => {
    if (text.trim()) parts.push({ type: 'html', html: text })
    text = ''
  }

  for (const node of [...body.childNodes]) {
    if (!(node instanceof Element)) {
      // текст поза абзацами: екрануємо назад через textContent
      const holder = document.createElement('p')
      holder.textContent = node.textContent
      if (node.textContent?.trim()) text += holder.outerHTML
      continue
    }
    // мітка може опинитися всередині цитати чи списку — показуємо її одразу після цього блоку
    const embeds = node.matches('[data-embed]') ? [node] : [...node.querySelectorAll('[data-embed]')]
    if (embeds[0] !== node) {
      embeds.forEach((e) => e.remove())
      text += node.outerHTML
    }
    for (const element of embeds) {
      const embed = readEmbed(element)
      if (!embed) continue
      flush()
      parts.push({ type: 'embed', embed })
    }
  }
  flush()
  return parts
}

const YOUTUBE =
  /^(?:https?:\/\/)?(?:www\.|m\.)?(?:youtube\.com\/(?:watch\?(?:.*&)?v=|shorts\/|embed\/)|youtu\.be\/|youtube-nocookie\.com\/embed\/)([A-Za-z0-9_-]{11})(?:[?&#/].*)?$/i

/** Код відео з посилання (ті самі формати, що й на бекенді) або null. */
export const youTubeId = (url: string) => YOUTUBE.exec(url.trim())?.[1] ?? null
