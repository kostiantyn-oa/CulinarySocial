/** Типи відповідей бекенда (JSON у camelCase, enum-и рядками). */

export type Role = 'User' | 'Chef' | 'Moderator' | 'Admin'

export interface UserResponse {
  id: string
  email: string
  userName: string
  displayName: string
  avatarId: string | null
  emailConfirmed: boolean
  hasPassword: boolean
  isGoogleLinked: boolean
  roles: Role[]
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  user: UserResponse
  /** true — акаунт щойно створено через Google */
  isNewUser: boolean
}

// ---------- Довідники ----------

export type IngredientStatus = 'Pending' | 'Approved' | 'Rejected' | 'Merged'

export interface IngredientDto {
  id: string
  name: string
  categoryId: string | null
  isVegan: boolean
  isVegetarian: boolean
  isBasic: boolean
  status: IngredientStatus
  /** Коди алергенів: gluten, milk… */
  allergens: string[]
  /** Якщо знайдено за синонімом — який саме */
  matchedSynonym: string | null
}

export interface SuggestIngredientResult {
  ingredient: IngredientDto
  alreadyExists: boolean
}

export interface DictionaryItem {
  id: string
  name: string
  slug: string
}

export type UnitGroup = 'Mass' | 'Volume' | 'Piece' | 'Other'

export interface UnitDto {
  id: string
  name: string
  abbreviation: string
  group: UnitGroup
  factorToBase: number
}

export type DictionaryType = 'allergens' | 'categories' | 'cuisines' | 'tags' | 'ingredient-categories'

// ---------- Медіа ----------

export interface MediaResponse {
  id: string
  url: string
  width: number
  height: number
  contentType: string
  size: number
}

// ---------- Рецепти ----------

export type Difficulty = 'Easy' | 'Medium' | 'Hard'
export type RecipeStatus = 'Draft' | 'Published' | 'Hidden'

/** Фото, на яке посилається рецепт (обкладинка, галерея, крок). */
export interface MediaRef {
  id: string
  url: string
  width: number
  height: number
}

export interface EditorIngredientDto {
  id: string
  ingredient: IngredientDto
  amount: number | null
  unitId: string | null
  note: string | null
  isOptional: boolean
  isMain: boolean
}

export interface EditorIngredientGroupDto {
  id: string
  title: string | null
  ingredients: EditorIngredientDto[]
}

export interface EditorStepDto {
  id: string
  text: string
  image: MediaRef | null
  timerSeconds: number | null
}

/** Рецепт для редактора (GET /recipes/{id}/edit і відповідь на збереження). */
export interface RecipeEditorDto {
  id: string
  slug: string
  status: RecipeStatus
  version: number
  publishedAt: string | null
  updatedAt: string
  title: string
  description: string | null
  cover: MediaRef | null
  cuisineId: string | null
  categoryId: string | null
  difficulty: Difficulty
  prepMinutes: number | null
  cookMinutes: number | null
  servings: number
  videoUrl: string | null
  tipsHtml: string | null
  storyHtml: string | null
  gallery: MediaRef[]
  tagIds: string[]
  ingredientGroups: EditorIngredientGroupDto[]
  steps: EditorStepDto[]
  isVegan: boolean
  isVegetarian: boolean
  isGlutenFree: boolean
  isLactoseFree: boolean
  allergenSlugs: string[]
  /** Що заважає публікації (порожньо — можна публікувати) */
  publishProblems: string[]
}

export interface SaveRecipeRequest {
  title: string
  description: string | null
  coverId: string | null
  cuisineId: string | null
  categoryId: string | null
  difficulty: Difficulty
  prepMinutes: number | null
  cookMinutes: number | null
  servings: number
  videoUrl: string | null
  tipsHtml: string | null
  storyHtml: string | null
  galleryIds: string[]
  tagIds: string[]
  ingredientGroups: {
    id: string | null
    title: string | null
    ingredients: {
      id: string | null
      ingredientId: string
      amount: number | null
      unitId: string | null
      note: string | null
      isOptional: boolean
      isMain: boolean
    }[]
  }[]
  steps: { id: string | null; text: string; imageId: string | null; timerSeconds: number | null }[]
}

// ---------- Списки рецептів ----------

/** Формат сторінки списку: { items, page, pageSize, totalCount } */
export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface AuthorSummaryDto {
  id: string
  userName: string
  displayName: string
  avatarUrl: string | null
  /** Верифікований кухар */
  isVerified: boolean
}

export interface RecipeCardDto {
  id: string
  slug: string
  title: string
  description: string | null
  cover: MediaRef | null
  author: AuthorSummaryDto
  difficulty: Difficulty
  totalMinutes: number | null
  servings: number
  ratingAverage: number
  ratingCount: number
  likesCount: number
  isSignature: boolean
  isVegan: boolean
  isVegetarian: boolean
  isGlutenFree: boolean
  isLactoseFree: boolean
  allergenSlugs: string[]
  status: RecipeStatus
  publishedAt: string | null
  updatedAt: string
}

export interface StudioRecipesDto {
  recipes: PagedResult<RecipeCardDto>
  counts: { all: number; draft: number; published: number; hidden: number }
}

// ---------- Сторінка рецепта ----------

export interface UnitRefDto {
  id: string
  name: string
  abbreviation: string
}

export interface RecipeIngredientViewDto {
  /** Id рядка — за ним зіставляються перераховані кількості */
  id: string
  ingredientId: string
  name: string
  /** null — «за смаком» */
  amount: number | null
  unit: UnitRefDto | null
  note: string | null
  isOptional: boolean
  isMain: boolean
  allergenSlugs: string[]
}

export interface RecipeDetailDto {
  id: string
  slug: string
  title: string
  description: string | null
  cover: MediaRef | null
  gallery: MediaRef[]
  author: AuthorSummaryDto
  cuisine: DictionaryItem | null
  category: DictionaryItem | null
  tags: DictionaryItem[]
  difficulty: Difficulty
  prepMinutes: number | null
  cookMinutes: number | null
  totalMinutes: number | null
  servings: number
  videoUrl: string | null
  youTubeVideoId: string | null
  /** HTML, уже очищений на сервері (HtmlSanitizer) */
  tipsHtml: string | null
  storyHtml: string | null
  ingredientGroups: { id: string; title: string | null; ingredients: RecipeIngredientViewDto[] }[]
  steps: { id: string; number: number; text: string; image: MediaRef | null; timerSeconds: number | null }[]
  isVegan: boolean
  isVegetarian: boolean
  isGlutenFree: boolean
  isLactoseFree: boolean
  allergenSlugs: string[]
  ratingAverage: number
  ratingCount: number
  likesCount: number
  savesCount: number
  isSignature: boolean
  status: RecipeStatus
  version: number
  publishedAt: string | null
  updatedAt: string
  isOwner: boolean
}

export interface ScaledIngredientDto {
  id: string
  amount: number | null
  unit: UnitRefDto | null
  /** Для штук: точне значення до округлення */
  exactAmount: number | null
}

export interface RecipeScaleDto {
  baseServings: number
  servings: number
  ingredients: ScaledIngredientDto[]
}

export interface RecipeCatalogParams {
  q?: string
  category?: string
  cuisine?: string
  tag?: string
  difficulty?: Difficulty
  maxMinutes?: number
  diet?: string[]
  withoutAllergens?: string[]
  include?: string[]
  exclude?: string[]
  minRating?: number
  verifiedOnly?: boolean
  signatureOnly?: boolean
  author?: string
  sort?: 'Relevance' | 'Newest' | 'Rating' | 'Popular' | 'Time'
  page?: number
  pageSize?: number
}
