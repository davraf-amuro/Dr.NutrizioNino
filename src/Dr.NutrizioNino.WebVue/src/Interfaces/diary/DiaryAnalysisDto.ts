import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'

/** Riepilogo di un giorno con voci (GET diary/days); totali sottostimati se unresolvedCount > 0 */
export interface DiaryDaySummaryDto {
  day: string
  entryCount: number
  mealCount: number
  unresolvedCount: number
  kcal: number
  protein: number
  carbs: number
  fat: number
  fiber: number
  sugars: number
  salt: number
  /** Obiettivo valido in quel giorno */
  target: DiaryTargetDto | null
}

export interface DiaryDaysDto {
  days: DiaryDaySummaryDto[]
  target: DiaryTargetDto | null
}

export interface DiaryAnalysisNutrientDto {
  nutrientId: string
  name: string
  unit: string
  order: number
}

export interface DiaryNutrientValueDto {
  nutrientId: string
  total: number
}

/** sectionId null = voci senza sezione */
export interface DiaryAnalysisSectionDto {
  sectionId: string | null
  sectionName: string
  order: number
  values: DiaryNutrientValueDto[]
}

/** Giorno senza voci: sections e totals vuoti */
export interface DiaryAnalysisDayDto {
  day: string
  entryCount: number
  unresolvedCount: number
  sections: DiaryAnalysisSectionDto[]
  totals: DiaryNutrientValueDto[]
  /** Obiettivo valido in quel giorno */
  target: DiaryTargetDto | null
}

export interface DiaryAnalysisDto {
  nutrients: DiaryAnalysisNutrientDto[]
  target: DiaryTargetDto | null
  days: DiaryAnalysisDayDto[]
}

/** Massimo di giorni confrontabili (uguale al limite del validatore API) */
export const MAX_COMPARED_DAYS = 8
