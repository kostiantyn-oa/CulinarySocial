/** Розділи сайту для мобільного меню та футера. */
export const SECTION_LINKS = [
  { to: '/recipes', label: 'Рецепти' },
  { to: '/chefs', label: 'Кухарі' },
  { to: '/blog', label: 'Блог' },
  { to: '/menus', label: 'Сети меню' },
] as const

export const ASSISTANT_LINK = { to: '/assistant', label: 'Що приготувати?' } as const

export const CREATE_LINKS = [
  { to: '/recipes/new', label: 'Рецепт', chefOnly: false },
  { to: '/blog/new', label: 'Блог-пост', chefOnly: true },
  { to: '/menus/new', label: 'Сет меню', chefOnly: true },
] as const
