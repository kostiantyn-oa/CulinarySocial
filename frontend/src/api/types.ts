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
