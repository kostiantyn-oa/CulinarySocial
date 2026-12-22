import { api } from './client'
import type {
  AdaptationDiet,
  AskResultDto,
  AssistantQuotaDto,
  ChatMessage,
  DescriptionFiltersDto,
  DietAdaptResultDto,
  RecognizedProductsDto,
  ScalingTipsResultDto,
  SubstituteReason,
  SubstituteResultDto,
} from './types'

/** Culinary Assistant. Усі ендпоїнти — лише для авторизованих. */
export const assistantApi = {
  quota: () => api.get<AssistantQuotaDto>('/assistant/quota').then((r) => r.data),
  substitute: (body: { recipeId: string; recipeIngredientId: string; reason: SubstituteReason }) =>
    api.post<SubstituteResultDto>('/assistant/substitute', body).then((r) => r.data),
  dietAdapt: (body: { recipeId: string; diet: AdaptationDiet }) =>
    api.post<DietAdaptResultDto>('/assistant/diet-adapt', body).then((r) => r.data),
  scalingTips: (body: { recipeId: string; servings: number }) =>
    api.post<ScalingTipsResultDto>('/assistant/scaling-tips', body).then((r) => r.data),
  ask: (body: { recipeId: string; question: string; history: ChatMessage[] }) =>
    api.post<AskResultDto>('/assistant/ask', body).then((r) => r.data),
  searchByDescription: (text: string) =>
    api.post<DescriptionFiltersDto>('/assistant/search-by-description', { text }).then((r) => r.data),
  parseIngredients: (text: string) => api.post<RecognizedProductsDto>('/assistant/parse-ingredients', { text }).then((r) => r.data),
  recognizePhoto: (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return api.post<RecognizedProductsDto>('/assistant/recognize-photo', form).then((r) => r.data)
  },
  feedback: (body: { requestId: string; isPositive: boolean }) => api.post('/assistant/feedback', body),
}
