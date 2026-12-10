export type MeasureSourceType = 'food' | 'recipe'

export interface PortionMeasureDto {
  id: string
  name: string
  grams: number
  displayOrder: number
}

export interface PortionMeasureRequest {
  name: string
  grams: number
  displayOrder: number
}
