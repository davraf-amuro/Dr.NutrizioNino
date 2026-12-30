import type { NutritionalTargetDto, TargetRangeDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import { targetKeyForName } from '@/modules/diary/diaryAnalysis'

export type NumericTargetField = 'kcalTarget' | 'carbsTarget' | 'proteinTarget' | 'fiberTarget' | 'fatTarget'

// Nome nutriente (griglia/grafico) → campo target corrispondente
export const TARGET_FIELD_BY_NUTRIENT: Record<string, NumericTargetField> = {
  Energia: 'kcalTarget',
  Carboidrati: 'carbsTarget',
  Proteine: 'proteinTarget',
  Fibre: 'fiberTarget',
  Grassi: 'fatTarget'
}

// Valore target per il nome nutriente dato, null se non mappato o non impostato
export const getTargetValue = (target: NutritionalTargetDto | null, nutrientName: string): number | null => {
  const field = TARGET_FIELD_BY_NUTRIENT[nutrientName]
  const value = field ? target?.[field] : null
  return value ?? null
}

// Range corretto per il nome nutriente dato, null se non mappato o non impostato
export const getTargetRange = (target: NutritionalTargetDto | null, nutrientName: string): TargetRangeDto | null => {
  const key = targetKeyForName(nutrientName)
  return key ? (target?.ranges[key] ?? null) : null
}
