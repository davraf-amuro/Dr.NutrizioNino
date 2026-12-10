import type { PortionMeasureDto } from '@/Interfaces/measures/PortionMeasureDto'

export type DiaryItemType = 'food' | 'recipe'

export interface DiaryItemDto {
  type: DiaryItemType
  id: string
  name: string
  detail: string | null
  measures: PortionMeasureDto[]
  lastMeasureId: string | null
}
