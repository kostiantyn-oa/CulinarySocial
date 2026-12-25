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
/** Однаковий для рецептів, постів і сетів меню */
export type ContentStatus = 'Draft' | 'Published' | 'Hidden'
export type RecipeStatus = ContentStatus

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
  isSignature: boolean
  /** Скільки фірмових рецептів у автора (ліміт — 5) */
  signatureCount: number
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
  /** null — користувач не кухар */
  chef: ChefProfileDto | null
}

export interface UpdateProfileRequest {
  displayName: string
  userName: string
  bio: string | null
  city: string | null
  avatarId: string | null
  socialLinks: SocialLinkDto[]
  chef: ChefProfileDto | null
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
  /** Лише для верифікованих кухарів */
  chef: ChefProfileDto | null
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
  /** Приховано модерацією: тексту й автора немає */
  isHidden: boolean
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
  type: 'Recipe' | 'Post' | 'MenuSet'
  publishedAt: string
  /** Заповнене рівно одне з трьох — відповідно до type */
  recipe: RecipeCardDto | null
  post: BlogPostCardDto | null
  menu: MenuSetCardDto | null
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
  fromFollowing: FeedItemDto[] | null
  popularThisWeek: RecipeCardDto[]
  signature: RecipeCardDto[]
  newRecipes: RecipeCardDto[]
  /** true — «Нове від кухарів», false — просто «Нові рецепти» (кухарів ще немає) */
  newRecipesFromChefs: boolean
  menus: MenuSetCardDto[]
  posts: BlogPostCardDto[]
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

// ---------- Кухарі й верифікація ----------

export type ChefSpecialization =
  | 'Baking'
  | 'Desserts'
  | 'Meat'
  | 'Fish'
  | 'Soups'
  | 'Salads'
  | 'Grill'
  | 'Vegetarian'
  | 'Vegan'
  | 'Healthy'
  | 'Kids'
  | 'Ukrainian'
  | 'WorldCuisine'
  | 'Drinks'

export interface ChefProfileDto {
  specializations: ChefSpecialization[]
  experience: string | null
  workplace: string | null
}

export interface ChefCardDto {
  author: AuthorSummaryDto
  city: string | null
  bio: string | null
  specializations: ChefSpecialization[]
  recipesCount: number
  followersCount: number
  isFollowedByMe: boolean
}

export type VerificationStatus = 'Pending' | 'Approved' | 'Rejected'

export interface EligibilityDto {
  isChef: boolean
  emailConfirmed: boolean
  publishedRecipes: number
  requiredRecipes: number
  hasPending: boolean
  /** Після відмови: коли можна подати знову */
  retryAt: string | null
  canApply: boolean
}

export interface VerificationBody {
  text: string
  links: string[]
  photoIds: string[]
}

export interface VerificationRequestDto {
  id: string
  text: string
  links: string[]
  photos: MediaRef[]
  status: VerificationStatus
  moderatorComment: string | null
  createdAt: string
  reviewedAt: string | null
}

export interface ModerationVerificationDto {
  request: VerificationRequestDto
  /** null — акаунт видалено */
  applicant: AuthorSummaryDto | null
  publishedRecipes: number
  moderatorName: string | null
  /** false — власна заявка: її розглядає інший модератор */
  canReview: boolean
}

export interface SignatureStateDto {
  isSignature: boolean
  count: number
  max: number
}

export interface SuggestResultDto {
  recipes: { slug: string; title: string; cover: MediaRef | null }[]
  authors: AuthorSummaryDto[]
}

// ---------- Блог ----------

export interface TagRefDto {
  slug: string
  name: string
}

/** Тег у фільтрі блогу чи каталогу сетів; count — скільки за ним записів */
export interface TagCountDto extends TagRefDto {
  count: number
}

export interface BlogPostCardDto {
  id: string
  slug: string
  title: string
  /** Початок тексту */
  excerpt: string | null
  cover: MediaRef | null
  author: AuthorSummaryDto
  tags: TagRefDto[]
  readingMinutes: number
  likesCount: number
  status: ContentStatus
  publishedAt: string | null
  updatedAt: string
}

export interface BlogPostDto {
  id: string
  slug: string
  title: string
  cover: MediaRef | null
  author: AuthorSummaryDto
  tags: TagRefDto[]
  /** Очищений HTML із мітками <div data-embed data-id> */
  contentHtml: string | null
  images: MediaRef[]
  /** Рецепти для міток — лише досі опубліковані */
  recipes: RecipeCardDto[]
  readingMinutes: number
  likesCount: number
  status: ContentStatus
  publishedAt: string | null
  updatedAt: string
  isOwner: boolean
  isLikedByMe: boolean
  isAuthorFollowedByMe: boolean
}

export interface BlogPostEditorDto {
  id: string
  slug: string
  status: ContentStatus
  title: string
  cover: MediaRef | null
  contentHtml: string | null
  images: MediaRef[]
  recipes: RecipeCardDto[]
  tagIds: string[]
  readingMinutes: number
  publishedAt: string | null
  updatedAt: string
  publishProblems: string[]
}

export interface SavePostRequest {
  title: string
  coverId: string | null
  contentHtml: string | null
  tagIds: string[]
}

export interface StatusCountsDto {
  all: number
  draft: number
  published: number
  hidden: number
}

export interface StudioPostsDto {
  posts: PagedResult<BlogPostCardDto>
  counts: StatusCountsDto
}

// ---------- Сети меню ----------

/** Секції («Закуска», «Десерт») або дні («Меню на тиждень») */
export type MenuLayout = 'Sections' | 'Days'

export interface CookingTime {
  /** Сума часу страв; null — час не вказано ніде */
  minutes: number | null
  /** У частини рецептів часу немає: сума — «щонайменше стільки» */
  isPartial: boolean
}

export interface MenuSetCardDto {
  id: string
  slug: string
  title: string
  description: string | null
  cover: MediaRef | null
  author: AuthorSummaryDto
  tags: TagRefDto[]
  layout: MenuLayout
  sectionsCount: number
  recipesCount: number
  time: CookingTime
  likesCount: number
  savesCount: number
  status: ContentStatus
  publishedAt: string | null
  updatedAt: string
}

export interface MenuSectionDto {
  id: string
  /** null — день без назви */
  title: string | null
  time: CookingTime
  recipes: RecipeCardDto[]
}

export interface MenuSetDto extends Omit<MenuSetCardDto, 'sectionsCount' | 'recipesCount'> {
  sections: MenuSectionDto[]
  /** Страви, рецепти яких видалено або приховано */
  unavailableCount: number
  isOwner: boolean
  isLikedByMe: boolean
  isSavedByMe: boolean
  isAuthorFollowedByMe: boolean
}

export interface MenuEditorItemDto {
  recipeId: string
  /** null — рецепт недоступний */
  recipe: RecipeCardDto | null
  isAvailable: boolean
}

export interface MenuSetEditorDto {
  id: string
  slug: string
  status: ContentStatus
  title: string
  description: string | null
  cover: MediaRef | null
  layout: MenuLayout
  sections: { title: string | null; items: MenuEditorItemDto[] }[]
  tagIds: string[]
  publishedAt: string | null
  updatedAt: string
  publishProblems: string[]
}

export interface SaveMenuRequest {
  title: string
  description: string | null
  coverId: string | null
  layout: MenuLayout
  sections: { title: string | null; recipeIds: string[] }[]
  tagIds: string[]
}

export interface MenuIngredientDto {
  name: string
  note: string | null
  isOptional: boolean
  amount: number | null
  unit: UnitRefDto | null
  exactAmount: number | null
}

export interface MenuScaleDto {
  guests: number
  recipes: { recipeId: string; baseServings: number; ingredients: MenuIngredientDto[] }[]
}

export interface StudioMenusDto {
  menus: PagedResult<MenuSetCardDto>
  counts: StatusCountsDto
}

// ---------- Статистика в Студії ----------

export type StatsDays = 7 | 30 | 90

export interface ActivityTotalsDto {
  views: number
  likes: number
  saves: number
}

export interface DailyActivityDto extends ActivityTotalsDto {
  /** Київська дата, yyyy-MM-dd */
  date: string
}

export interface RecipeStatsRowDto extends ActivityTotalsDto {
  id: string
  slug: string
  title: string
  cover: MediaRef | null
}

export interface StudioStatsDto {
  days: number
  from: string
  to: string
  current: ActivityTotalsDto
  /** Такий самий попередній період */
  previous: ActivityTotalsDto
  followersCount: number
  newFollowers: number
  previousNewFollowers: number
  daily: DailyActivityDto[]
  recipes: RecipeStatsRowDto[]
}

export interface RecipeStatsDto {
  id: string
  slug: string
  title: string
  days: number
  current: ActivityTotalsDto
  previous: ActivityTotalsDto
  daily: DailyActivityDto[]
}

// ---------- Сповіщення ----------

export type NotificationType =
  | 'NewRecipe'
  | 'NewPost'
  | 'NewMenuSet'
  | 'NewComment'
  | 'CommentReply'
  | 'NewReview'
  | 'ReviewReply'
  | 'NewFollower'
  | 'AuthorsChoice'
  | 'VerificationApproved'
  | 'VerificationRejected'
  | 'ContentHidden'
  | 'ContentDeleted'
  | 'ContentRestored'
  | 'AppealRejected'
  | 'Warning'
  | 'Blocked'
  | 'IngredientRejected'

/** Посилання на рецепт, пост або сет — у сповіщеннях і модерації */
export interface ContentLinkDto {
  kind: 'Recipe' | 'Post' | 'MenuSet'
  id: string
  slug: string
  title: string
  /** false — видалено або приховано: назву показуємо без посилання */
  isAvailable: boolean
}

export interface NotificationDto {
  id: string
  type: NotificationType
  /** null — рішення модератора або акаунт видалено */
  actor: AuthorSummaryDto | null
  target: ContentLinkDto | null
  /** Чого стосується рішення модерації: самого запису чи коментаря або відгуку під ним */
  subject: 'Content' | 'Comment' | 'Review'
  text: string | null
  createdAt: string
  isRead: boolean
}

/** true — такі сповіщення надходять */
export interface NotificationSettingsDto {
  newContent: boolean
  comments: boolean
  replies: boolean
  reviews: boolean
  followers: boolean
  authorsChoice: boolean
}

// ---------- Модерація ----------

export type ModerationTargetType = 'Recipe' | 'Post' | 'MenuSet' | 'Comment' | 'Review' | 'User' | 'Ingredient'
export type ReportReason = 'Spam' | 'Offensive' | 'Plagiarism' | 'WrongCategory' | 'Other'
export type SanctionType = 'Warning' | 'TemporaryBlock' | 'PermanentBlock'
export type ModerationDecision = 'Reject' | 'Hide' | 'Delete' | 'SanctionOnly'
export type ModerationActionType =
  | 'ReportsRejected'
  | 'AutoHidden'
  | 'ContentHidden'
  | 'ContentDeleted'
  | 'ContentRestored'
  | 'AppealRejected'
  | 'UserWarned'
  | 'UserBlocked'
  | 'UserUnblocked'
  | 'VerificationApproved'
  | 'VerificationRejected'
  | 'IngredientApproved'
  | 'IngredientRejected'
  | 'IngredientMerged'
  | 'RolesChanged'

/** Чому мій запис приховано */
export interface HiddenContentDto {
  reason: string | null
  hiddenAt: string | null
  reportsPending: boolean
  appealPending: boolean
  lastRejection: string | null
  canAppeal: boolean
}

export interface ModerationCountsDto {
  reports: number
  appeals: number
  verifications: number
  ingredients: number
}

/** Об'єкт скарги, як його бачить модератор */
export interface ModeratedItemDto {
  type: ModerationTargetType
  id: string
  /** null — акаунт видалено */
  author: AuthorSummaryDto | null
  label: string
  text: string | null
  photos: MediaRef[]
  /** Сам запис або той, під яким залишено коментар чи відгук; для профілю — null */
  link: ContentLinkDto | null
  isHidden: boolean
  isDeleted: boolean
}

export interface ReportDto {
  reporter: AuthorSummaryDto | null
  reason: ReportReason
  comment: string | null
  createdAt: string
}

export interface ReportGroupDto {
  item: ModeratedItemDto
  count: number
  firstAt: string
  reasons: { reason: ReportReason; count: number }[]
  reports: ReportDto[]
  /** Скільки санкцій автор уже мав */
  warnings: number
  canModerate: boolean
  canSanction: boolean
}

export interface SanctionInput {
  type: SanctionType
  /** Лише для тимчасового блокування */
  days: number | null
}

export interface ResolveReportsBody {
  decision: ModerationDecision
  reason: string | null
  sanction: SanctionInput | null
}

export interface AppealDto {
  id: string
  item: ModeratedItemDto
  message: string | null
  hiddenReason: string | null
  createdAt: string
  canModerate: boolean
}

export interface PendingIngredientDto {
  id: string
  name: string
  suggestedBy: AuthorSummaryDto | null
  recipesCount: number
  createdAt: string
}

export interface IngredientInput {
  name: string
  categoryId: string
  isVegan: boolean
  isVegetarian: boolean
  isBasic: boolean
  allergenIds: string[]
  synonyms: string[]
}

export interface SanctionDto {
  type: SanctionType
  until: string | null
  reason: string
  moderatorName: string | null
  createdAt: string
}

export interface ModerationUserDto {
  user: AuthorSummaryDto
  isBlocked: boolean
  /** null для заблокованого — безстроково */
  blockedUntil: string | null
  blockReason: string | null
  canSanction: boolean
  sanctions: SanctionDto[]
}

export interface ModerationLogDto {
  id: string
  type: ModerationActionType
  /** null — дію виконала система */
  moderatorName: string | null
  targetType: ModerationTargetType
  targetId: string
  label: string
  reason: string | null
  createdAt: string
  item: ModeratedItemDto | null
  canRestore: boolean
}

// ---------- Адмін-панель ----------

export interface MetricDto {
  total: number
  /** Нових за 7 днів */
  current: number
  /** Нових за попередні 7 днів */
  previous: number
}

export interface DashboardDayDto {
  date: string
  users: number
  recipes: number
  /** Відгуки й коментарі разом */
  discussions: number
  views: number
}

export interface AdminDashboardDto {
  from: string
  to: string
  users: MetricDto
  recipes: MetricDto
  reviews: MetricDto
  activeUsers: number
  previousActiveUsers: number
  daily: DashboardDayDto[]
  assistant: { enabled: boolean; isMock: boolean; callsToday: number; globalDailyLimit: number; weekRequests: number }
}

export type AdminUserFilter = 'All' | 'Chefs' | 'Moderators' | 'Admins' | 'Blocked' | 'Deactivated'

export interface AdminUserDto {
  user: AuthorSummaryDto
  email: string
  emailConfirmed: boolean
  /** Без базової User */
  roles: Role[]
  isBlocked: boolean
  /** null для заблокованого — безстроково */
  blockedUntil: string | null
  isDeactivated: boolean
  createdAt: string
  recipesCount: number
  isMe: boolean
}

/** Довідники, які веде адміністратор (алергени закріплено регламентом ЄС) */
export type AdminDictionaryType = 'categories' | 'cuisines' | 'tags' | 'units' | 'ingredient-categories'

export interface AdminDictionaryItemDto {
  id: string
  name: string
  slug: string | null
  sortOrder: number
  usageCount: number
  /** Далі — лише в одиниць виміру */
  abbreviation: string | null
  group: UnitGroup | null
  factorToBase: number | null
}

export interface DictionaryItemInput {
  name: string
  sortOrder: number | null
  abbreviation: string | null
  group: UnitGroup | null
  factorToBase: number | null
}

export interface AdminIngredientDto extends Omit<IngredientInput, 'categoryId'> {
  id: string
  categoryId: string | null
  recipesCount: number
}

export interface AiSettingsInput {
  enabled: boolean
  useMock: boolean
  model: string
  userDailyLimit: number
  globalDailyLimit: number
}

export interface AiSettingsDto extends AiSettingsInput {
  fallbackModel: string
  /** Сам ключ сервер не віддає */
  hasApiKey: boolean
}

export type AiRequestType = 'Substitute' | 'DietAdapt' | 'ScalingTips' | 'Ask' | 'SearchByDescription' | 'ParseIngredients' | 'RecognizePhoto'

export interface AiDayDto {
  date: string
  answers: number
  fromCache: number
  failed: number
}

export interface AiTypeStatsDto {
  type: AiRequestType
  answers: number
  fromCache: number
  failed: number
  positive: number
  negative: number
}

export interface AiStatsDto {
  days: number
  answers: number
  fromCache: number
  failed: number
  /** Скільки з відповідей — тестового режиму */
  mock: number
  tokens: number
  averageMs: number | null
  positive: number
  negative: number
  users: number
  callsToday: number
  globalDailyLimit: number
  daily: AiDayDto[]
  byType: AiTypeStatsDto[]
}
