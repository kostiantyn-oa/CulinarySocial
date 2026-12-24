import { useQueryClient } from '@tanstack/react-query'
import { recipesApi } from '../../../api/recipes'
import type { RecipeDetailDto } from '../../../api/types'
import { LikeToggle } from '../../likes/LikeToggle'

export function LikeButton({ recipe }: { recipe: RecipeDetailDto }) {
  const queryClient = useQueryClient()
  return (
    <LikeToggle
      isLiked={recipe.isLikedByMe}
      likesCount={recipe.likesCount}
      request={(like) => (like ? recipesApi.like(recipe.id) : recipesApi.unlike(recipe.id))}
      onChanged={(result) =>
        queryClient.setQueryData<RecipeDetailDto>(['recipes', 'detail', recipe.slug], (old) =>
          old ? { ...old, isLikedByMe: result.isLiked, likesCount: result.likesCount } : old,
        )
      }
    />
  )
}
