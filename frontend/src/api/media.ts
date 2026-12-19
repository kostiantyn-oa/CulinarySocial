import { api } from './client'
import type { MediaResponse } from './types'

export const mediaApi = {
  /** multipart/form-data, поле «file». onProgress — відсоток 0…100. */
  upload: (file: File, onProgress?: (percent: number) => void, signal?: AbortSignal) => {
    const form = new FormData()
    form.append('file', file)
    return api
      .post<MediaResponse>('/media', form, {
        signal,
        onUploadProgress: (event) => {
          if (onProgress && event.total) onProgress(Math.round((event.loaded / event.total) * 100))
        },
      })
      .then((r) => r.data)
  },
  remove: (id: string) => api.delete(`/media/${id}`).then(() => undefined),
}
