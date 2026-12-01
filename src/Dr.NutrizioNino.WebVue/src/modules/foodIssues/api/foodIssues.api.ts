import { apiClient } from '@/core/http/apiClient'
import type {
  FoodIssueDto,
  FoodIssueFilter,
  FoodIssueOpenCountDto
} from '@/Interfaces/foodIssues/FoodIssueDto'

export const getFoodIssues = async (filter: FoodIssueFilter): Promise<FoodIssueDto[]> => {
  const params: Record<string, string> = { status: filter.status }
  if (filter.batchId) params.batchId = filter.batchId
  if (filter.foodId) params.foodId = filter.foodId
  const response = await apiClient.get<FoodIssueDto[]>('/food-issues', { params })
  return response.data
}

export const getOpenCounts = async (): Promise<FoodIssueOpenCountDto[]> => {
  const response = await apiClient.get<FoodIssueOpenCountDto[]>('/food-issues/open-counts')
  return response.data
}

export const resolveIssue = async (id: string): Promise<void> => {
  await apiClient.post(`/food-issues/${id}/resolve`)
}
