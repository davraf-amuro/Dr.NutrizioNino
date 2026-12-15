import { apiClient } from '@/core/http/apiClient'
import type { DiaryAnalysisDto, DiaryDaysDto } from '@/Interfaces/diary/DiaryAnalysisDto'

export const getDiaryDays = async (from: string, to: string): Promise<DiaryDaysDto> => {
  const response = await apiClient.get<DiaryDaysDto>('/diary/days', { params: { from, to } })
  return response.data
}

// days ripetuto nella query (days=a&days=b), non days[]=a: indexes null disattiva le parentesi
export const getDiaryAnalysis = async (days: string[]): Promise<DiaryAnalysisDto> => {
  const response = await apiClient.get<DiaryAnalysisDto>('/diary/analysis', {
    params: { days },
    paramsSerializer: { indexes: null }
  })
  return response.data
}
