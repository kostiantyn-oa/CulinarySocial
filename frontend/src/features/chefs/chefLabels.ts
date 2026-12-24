import type { ChefSpecialization } from '../../api/types'

export const MAX_SPECIALIZATIONS = 3

/** Порядок — як у списку вибору */
export const SPECIALIZATION_LABELS: Record<ChefSpecialization, string> = {
  Baking: 'Випічка і хліб',
  Desserts: 'Десерти',
  Meat: "М'ясо і птиця",
  Fish: 'Риба і морепродукти',
  Soups: 'Супи',
  Salads: 'Салати й закуски',
  Grill: 'Гриль і барбекю',
  Vegetarian: 'Вегетаріанська кухня',
  Vegan: 'Веганська кухня',
  Healthy: 'Здорове харчування',
  Kids: 'Дитяче меню',
  Ukrainian: 'Українська кухня',
  WorldCuisine: 'Кухні світу',
  Drinks: 'Напої',
}

export const SPECIALIZATIONS = Object.keys(SPECIALIZATION_LABELS) as ChefSpecialization[]

export const isSpecialization = (value: string | null): value is ChefSpecialization => value !== null && value in SPECIALIZATION_LABELS
