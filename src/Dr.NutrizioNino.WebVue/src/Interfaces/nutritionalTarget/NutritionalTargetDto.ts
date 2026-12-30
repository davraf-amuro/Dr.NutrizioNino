/** Origine dell'obiettivo: a mano, dalla scheda Sciaudone o dalla scheda energetica */
export type NutritionalTargetSource = 'Manual' | 'Card' | 'Energy'

/** Estremi del range corretto (kcal o grammi); max null = solo minimo */
export interface TargetRangeDto {
  min: number
  max: number | null
}

/** Range di ogni voce, null se la voce non ha un obiettivo */
export interface TargetRangesDto {
  kcal: TargetRangeDto | null
  carbs: TargetRangeDto | null
  protein: TargetRangeDto | null
  fiber: TargetRangeDto | null
  fat: TargetRangeDto | null
}

export interface NutritionalTargetDto {
  kcalTarget: number | null
  carbsTarget: number | null
  proteinTarget: number | null
  fiberTarget: number | null
  fatTarget: number | null
  /** Primo giorno (YYYY-MM-DD) in cui vale l'obiettivo */
  validFrom: string
  updatedAt: string
  source: NutritionalTargetSource
  sourceCardId: string | null
  sourceEnergyCardId: string | null
  ranges: TargetRangesDto
}

export interface SetNutritionalTargetRequest {
  kcalTarget: number | null
  carbsTarget: number | null
  proteinTarget: number | null
  fiberTarget: number | null
  fatTarget: number | null
}
