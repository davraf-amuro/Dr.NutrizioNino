import { apiClient } from '@/core/http/apiClient'
import type {
  CreateDiaryEntryRequest,
  DiaryEntryDto,
  DiaryTotalsDto,
  UpdateDiaryEntryRequest
} from '@/Interfaces/diary/DiaryDto'

export const getDiaryEntries = async (day: string): Promise<DiaryEntryDto[]> => {
  const response = await apiClient.get<DiaryEntryDto[]>('/diary', { params: { day } })
  return response.data
}

export const getDiaryTotals = async (day: string): Promise<DiaryTotalsDto> => {
  const response = await apiClient.get<DiaryTotalsDto>('/diary/totals', { params: { day } })
  return response.data
}

export const getUnresolvedEntries = async (): Promise<DiaryEntryDto[]> => {
  const response = await apiClient.get<DiaryEntryDto[]>('/diary/unresolved')
  return response.data
}

export const createDiaryEntry = async (request: CreateDiaryEntryRequest): Promise<void> => {
  await apiClient.post('/diary/entries', request)
}

export const updateDiaryEntry = async (
  id: string,
  request: UpdateDiaryEntryRequest
): Promise<void> => {
  await apiClient.put(`/diary/entries/${id}`, request)
}

export const deleteDiaryEntry = async (id: string): Promise<void> => {
  await apiClient.delete(`/diary/entries/${id}`)
}
