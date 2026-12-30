import type { TargetRangesDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import type { DiaryAnalysisNutrientDto } from '@/Interfaces/diary/DiaryAnalysisDto'

export interface DiaryEntryDto {
  id: string
  eatenAt: string
  sectionId: string | null
  sectionName: string | null
  foodId: string | null
  foodName: string
  grams: number
  kcal: number | null
  recipeId: string | null
  measureId: string | null
  measureLabel: string | null
  measureQuantity: number | null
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
  fiber: number | null
  fat: number | null
  ranges: TargetRangesDto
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
  recipeId: string | null
  foodName: string | null
  /** Obbligatorio solo senza misura: con misura il server calcola i grammi */
  grams?: number
  sectionId: string | null
  measureId?: string
  measureQuantity?: number
}

export interface UpdateDiaryEntryRequest {
  foodId?: string
  recipeId?: string
  foodName?: string
  grams?: number
  measureId?: string
  measureQuantity?: number
  sectionId?: string | null
  eatenAt?: string
}

/** Quantità di un nutriente per una voce, dallo snapshot (già riferita ai grammi mangiati) */
export interface DiaryEntryNutrientValueDto {
  entryId: string
  nutrientId: string
  quantity: number
}

/** Risposta di GET diary/day: le voci provvisorie non hanno valori */
export interface DiaryDayDetailDto {
  day: string
  entries: DiaryEntryDto[]
  nutrients: DiaryAnalysisNutrientDto[]
  values: DiaryEntryNutrientValueDto[]
  target: DiaryTargetDto | null
}
