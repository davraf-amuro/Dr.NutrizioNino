export interface DiaryEntryDto {
  id: string
  eatenAt: string
  sectionId: string | null
  sectionName: string | null
  foodId: string | null
  foodName: string
  grams: number
  kcal: number | null
}

export interface DiaryTotalDto {
  nutrientId: string
  name: string
  unit: string
  total: number
}

export interface DiaryTargetDto {
  kcal: number | null
  carbs: number | null
  protein: number | null
  fat: number | null
}

export interface DiaryTotalsDto {
  day: string
  totals: DiaryTotalDto[]
  target: DiaryTargetDto | null
}

export interface CreateDiaryEntryRequest {
  id?: string
  eatenAt: string
  foodId: string | null
  foodName: string | null
  grams: number
  sectionId: string | null
}

export interface UpdateDiaryEntryRequest {
  foodId?: string
  foodName?: string
  grams?: number
  sectionId?: string | null
  eatenAt?: string
}
