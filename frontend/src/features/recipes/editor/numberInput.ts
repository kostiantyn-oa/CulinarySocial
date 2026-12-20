/** Лише цифри й одна кома/крапка: «1,5», «200». */
export const decimalOnly = (value: string) => {
  const cleaned = value.replace(/[^\d.,]/g, '')
  const separator = cleaned.search(/[.,]/)
  return separator === -1 ? cleaned : cleaned.slice(0, separator + 1) + cleaned.slice(separator + 1).replace(/[.,]/g, '')
}

export const digitsOnly = (value: string) => value.replace(/\D/g, '')
