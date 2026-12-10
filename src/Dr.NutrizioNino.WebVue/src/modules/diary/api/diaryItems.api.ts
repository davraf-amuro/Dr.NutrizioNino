import { apiClient } from '@/core/http/apiClient'
import type { DiaryItemDto } from '@/Interfaces/diary/DiaryItemDto'

export const getDiaryItems = async (): Promise<DiaryItemDto[]> => {
  const response = await apiClient.get<DiaryItemDto[]>('/diary/items')
  return response.data
}
