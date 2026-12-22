/** Типи відповідей бекенда (JSON у camelCase, enum-и рядками). */

export type Role = 'User' | 'Chef' | 'Moderator' | 'Admin'

export interface UserResponse {
  id: string
  email: string
  userName: string
  displayName: string
  avatarId: string | null
  avatarUrl: string | null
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
  isLikedByMe: boolean
  /** Рецепт є хоча б в одній моїй колекції */
  isSavedByMe: boolean
  isAuthorFollowedByMe: boolean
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
  useDietProfile?: boolean
  author?: string
  sort?: 'Relevance' | 'Newest' | 'Rating' | 'Popular' | 'Time'
  page?: number
  pageSize?: number
}

// ---------- Мій акаунт і профілі ----------

export type SocialLinkType = 'Instagram' | 'YouTube' | 'TikTok' | 'Facebook' | 'Telegram' | 'Website'
export type Diet = 'Vegan' | 'Vegetarian' | 'GlutenFree' | 'LactoseFree'
export type ServerThemeMode = 'System' | 'Light' | 'Dark'
export type ServerAccentColor = 'Mono' | 'Purple' | 'Yellow' | 'Green'

export interface SocialLinkDto {
  type: SocialLinkType
  url: string
}

export interface MyProfileDto {
  displayName: string
  userName: string
  bio: string | null
  city: string | null
  avatar: MediaRef | null
  socialLinks: SocialLinkDto[]
}

export interface UpdateProfileRequest {
  displayName: string
  userName: string
  bio: string | null
  city: string | null
  avatarId: string | null
  socialLinks: SocialLinkDto[]
}

export interface DietProfileDto {
  allergenIds: string[]
  diets: Diet[]
  dislikedIngredients: IngredientDto[]
}

export interface SettingsDto {
  themeMode: ServerThemeMode
  accentColor: ServerAccentColor
  /** false — користувач ще не зберігав тему в профілі */
  isSaved: boolean
}

export interface PublicProfileDto {
  id: string
  userName: string
  displayName: string
  avatarUrl: string | null
  bio: string | null
  city: string | null
  socialLinks: SocialLinkDto[]
  isVerified: boolean
  joinedAt: string
  counts: { recipes: number; followers: number; following: number }
  isMe: boolean
  isFollowedByMe: boolean
}

export interface FollowListItemDto {
  id: string
  userName: string
  displayName: string
  avatarUrl: string | null
  isVerified: boolean
  isFollowedByMe: boolean
}

// ---------- Лайки й відгуки ----------

export interface LikeStateDto {
  isLiked: boolean
  likesCount: number
}

export interface ReviewDto {
  id: string
  recipeId: string
  /** null — акаунт видалено («Видалений користувач») */
  author: AuthorSummaryDto | null
  rating: number
  text: string
  photos: MediaRef[]
  isAuthorsChoice: boolean
  /** Готували «Мою версію» — позначка «Адаптовано: без горіхів» */
  adaptationTitle: string | null
  /** Лише для власника відгуку */
  adaptationId: string | null
  authorReply: string | null
  authorReplyAt: string | null
  createdAt: string
  isMine: boolean
}

export interface RatingBucketDto {
  rating: number
  count: number
}

export interface ReviewSummaryDto {
  average: number
  count: number
  /** Від 5 до 1 зірки */
  distribution: RatingBucketDto[]
  photosCount: number
}

export interface RecipeReviewsDto {
  summary: ReviewSummaryDto
  myReview: ReviewDto | null
  canReview: boolean
  isRecipeAuthor: boolean
  reviews: PagedResult<ReviewDto>
}

export interface ReviewPhotoDto {
  reviewId: string
  photo: MediaRef
  rating: number
  author: AuthorSummaryDto | null
  createdAt: string
}

export interface RecipeRefDto {
  id: string
  slug: string
  title: string
  cover: MediaRef | null
}

export interface UserReviewDto {
  review: ReviewDto
  recipe: RecipeRefDto
}

export interface ReviewRequest {
  rating: number
  text: string
  photoIds: string[]
  adaptationId: string | null
}

export interface ReviewsParams {
  rating?: number
  withPhotos?: boolean
  page: number
  pageSize: number
}

// ---------- Коментарі ----------

export interface CommentDto {
  id: string
  parentId: string | null
  /** null — акаунт видалено або коментар видалено (тоді isDeleted) */
  author: AuthorSummaryDto | null
  /** null — «Коментар видалено» */
  text: string | null
  isEdited: boolean
  isDeleted: boolean
  /** Позначка «Автор» — автор рецепта (поста, сету) */
  isByContentAuthor: boolean
  likesCount: number
  isLikedByMe: boolean
  createdAt: string
  isMine: boolean
  replies: CommentDto[]
}

export interface CommentsPageDto extends PagedResult<CommentDto> {
  /** Усі невидалені коментарі разом із відповідями (totalCount — лише гілки) */
  commentsCount: number
}

/** Об'єкт обговорення — рівно один із трьох */
export type CommentTarget = { recipeId: string } | { postId: string } | { menuSetId: string }

// ---------- Головна і стрічка ----------

/** Запис стрічки підписок; 'Post' і 'MenuSet' додадуться на етапі 8 */
export interface FeedItemDto {
  type: 'Recipe'
  publishedAt: string
  recipe: RecipeCardDto | null
}

export interface TopAuthorDto {
  author: AuthorSummaryDto
  /** Лайки й відгуки на рецептах автора за 30 днів */
  likesCount: number
  reviewsCount: number
  isFollowedByMe: boolean
}

export interface HomeDto {
  /** null — гість */
  fromFollowing: RecipeCardDto[] | null
  popularThisWeek: RecipeCardDto[]
  signature: RecipeCardDto[]
  newRecipes: RecipeCardDto[]
  /** true — «Нове від кухарів», false — просто «Нові рецепти» (кухарів ще немає) */
  newRecipesFromChefs: boolean
  topAuthors: TopAuthorDto[]
}

// ---------- Колекції ----------

export interface CollectionSummaryDto {
  id: string
  name: string
  description: string | null
  /** Власна обкладинка або фото першого рецепта */
  cover: MediaRef | null
  isPublic: boolean
  /** «Збережене»: не видаляється й не перейменовується */
  isDefault: boolean
  recipesCount: number
  containsRecipe: boolean
}

export interface CollectionDetailDto {
  id: string
  name: string
  description: string | null
  cover: MediaRef | null
  /** Лише власна обкладинка — для форми */
  customCover: MediaRef | null
  isPublic: boolean
  isDefault: boolean
  owner: AuthorSummaryDto
  isMine: boolean
  recipes: PagedResult<RecipeCardDto>
}

export interface CollectionRequest {
  name: string
  description: string | null
  coverId: string | null
  isPublic: boolean
}

export interface SaveStateDto {
  isSaved: boolean
  savesCount: number
}

// ---------- Список покупок ----------

export interface ShoppingListItemDto {
  id: string
  name: string
  /** null — «за смаком» або власний пункт */
  amount: number | null
  unit: UnitRefDto | null
  isChecked: boolean
  isCustom: boolean
}

export interface ShoppingListDto {
  /** category null — власні пункти й інгредієнти без категорії */
  groups: { category: string | null; items: ShoppingListItemDto[] }[]
  sources: { recipeId: string; slug: string; title: string; servings: number }[]
}

// ---------- Пошук за залишками ----------

export interface LeftoversRecipeDto {
  recipe: RecipeCardDto
  matchedCount: number
  requiredCount: number
  /** Назви продуктів, яких бракує */
  missing: string[]
}

export interface LeftoversResultDto {
  haveAll: LeftoversRecipeDto[]
  missingFew: LeftoversRecipeDto[]
}

// ---------- Culinary Assistant ----------

export type SubstituteReason = 'Allergy' | 'NotAvailable' | 'Dislike'
export type AdaptationDiet = 'Vegan' | 'Vegetarian' | 'GlutenFree' | 'LactoseFree' | 'Lenten' | 'Lighter' | 'MyProfile'

export interface AssistantQuotaDto {
  limit: number
  remaining: number
  resetsAt: string
  /** false — помічника вимкнено або вичерпано ліміт сайту */
  isAvailable: boolean
  isMock: boolean
}

export interface AssistantMeta {
  /** Для оцінки «корисно / некорисно» */
  requestId: string
  fromCache: boolean
  isMock: boolean
  remaining: number
}

export interface ReplacementDto {
  name: string
  /** null — продукту немає в довіднику, його алергени невідомі */
  ingredientId: string | null
  /** На всі порції оригінального рецепта; null — «за смаком» */
  amount: number | null
  unit: UnitRefDto | null
  effect: string
  allergenSlugs: string[]
  violatesDiet: boolean
}

export interface SubstituteResultDto {
  meta: AssistantMeta
  recipeIngredientId: string
  originalName: string
  servings: number
  options: ReplacementDto[]
  /** Скільки пропозицій ШІ відкинув код */
  rejectedCount: number
}

export interface DietAdaptResultDto {
  /** null — рецепт уже підходить, ШІ не знадобився */
  meta: AssistantMeta | null
  diet: AdaptationDiet
  alreadySuitable: boolean
  servings: number
  items: { recipeIngredientId: string; originalName: string; replacement: ReplacementDto | null }[]
  notes: string | null
}

export interface ScalingTipsResultDto {
  meta: AssistantMeta
  baseServings: number
  servings: number
  tips: string[]
}

// ---------- «Мої версії» рецептів ----------

export interface OriginalRecipeDto {
  id: string
  slug: string
  title: string
  cover: MediaRef | null
  author: AuthorSummaryDto
  servings: number
}

export interface AdaptationSummaryDto {
  id: string
  title: string
  servings: number
  replacementsCount: number
  /** Автор оновив рецепт після збереження версії */
  isOutdated: boolean
  createdAt: string
  /** null — оригінал видалено або приховано */
  recipe: OriginalRecipeDto | null
}

export interface AdaptedIngredientViewDto {
  id: string
  name: string
  amount: number | null
  unit: UnitRefDto | null
  exactAmount: number | null
  note: string | null
  isOptional: boolean
  allergenSlugs: string[]
  /** Не null — рядок замінено: що було в оригіналі */
  original: { name: string; amount: number | null; unit: UnitRefDto | null } | null
  comment: string | null
}

export interface SavedReplacementDto {
  /** null — автор прибрав інгредієнт з оригіналу */
  recipeIngredientId: string | null
  ingredientId: string
  name: string
  /** На baseServings порцій */
  amount: number | null
  unit: UnitRefDto | null
  comment: string | null
}

export interface AdaptationDetailDto {
  id: string
  title: string
  notes: string | null
  servings: number
  baseServings: number
  isOutdated: boolean
  createdAt: string
  recipe: OriginalRecipeDto | null
  groups: { id: string; title: string | null; ingredients: AdaptedIngredientViewDto[] }[]
  steps: RecipeDetailDto['steps']
  labels: Pick<RecipeDetailDto, 'isVegan' | 'isVegetarian' | 'isGlutenFree' | 'isLactoseFree' | 'allergenSlugs'> | null
  replacements: SavedReplacementDto[]
}

export interface ReplacementInput {
  recipeIngredientId: string
  ingredientId: string
  amount: number | null
  unitId: string | null
  comment: string | null
}

export interface AdaptationRequest {
  title: string
  servings: number
  notes: string | null
  replacements: ReplacementInput[]
  /** Лише для зміни: прибрати позначку «Оригінальний рецепт змінено» */
  acceptOriginal?: boolean
}

export interface ChatMessage {
  isUser: boolean
  text: string
}

export interface AskResultDto {
  meta: AssistantMeta
  answer: string
}

/** Фільтри каталогу, які ШІ побачив в описі; ids і коди вже перевірено за довідником */
export interface DescriptionFiltersDto {
  meta: AssistantMeta
  q: string | null
  category: string | null
  cuisine: string | null
  tag: string | null
  difficulty: Difficulty | null
  maxMinutes: number | null
  diet: Diet[]
  withoutAllergens: string[]
  include: string[]
  exclude: string[]
  unknown: string[]
}

export interface RecognizedProductsDto {
  /** null — ШІ не знадобився */
  meta: AssistantMeta | null
  products: { id: string; name: string }[]
  unknown: string[]
}
