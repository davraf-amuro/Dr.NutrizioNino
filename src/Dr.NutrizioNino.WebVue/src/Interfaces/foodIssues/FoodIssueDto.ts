export type FoodIssueStatus = 'open' | 'resolved' | 'all'

export interface FoodIssueDto {
  id: string
  foodId: string
  foodName: string
  code: string
  nutrientId: string | null
  nutrientName: string | null
  message: string
  severity: string
  source: string
  batchId: string | null
  createdAt: string
  resolvedAt: string | null
  resolvedBy: string | null
}

export interface FoodIssueOpenCountDto {
  foodId: string
  openCount: number
}

export interface FoodIssueFilter {
  status: FoodIssueStatus
  batchId?: string | null
  foodId?: string | null
}
