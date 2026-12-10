import { apiClient } from '@/core/http/apiClient'
import type {
  MeasureSourceType,
  PortionMeasureDto,
  PortionMeasureRequest
} from '@/Interfaces/measures/PortionMeasureDto'

const sourcePath = (sourceType: MeasureSourceType, sourceId: string): string =>
  sourceType === 'food' ? `/foods/${sourceId}/measures` : `/recipes/${sourceId}/measures`

export const getMeasures = async (
  sourceType: MeasureSourceType,
  sourceId: string
): Promise<PortionMeasureDto[]> => {
  const response = await apiClient.get<PortionMeasureDto[]>(sourcePath(sourceType, sourceId))
  return response.data
}

export const createMeasure = async (
  sourceType: MeasureSourceType,
  sourceId: string,
  request: PortionMeasureRequest
): Promise<PortionMeasureDto> => {
  const response = await apiClient.post<PortionMeasureDto>(
    sourcePath(sourceType, sourceId),
    request
  )
  return response.data
}

export const updateMeasure = async (
  id: string,
  request: PortionMeasureRequest
): Promise<PortionMeasureDto> => {
  const response = await apiClient.put<PortionMeasureDto>(`/measures/${id}`, request)
  return response.data
}

export const deleteMeasure = async (id: string): Promise<void> => {
  await apiClient.delete(`/measures/${id}`)
}
