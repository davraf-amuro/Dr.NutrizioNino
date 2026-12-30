export type EnergyPace = 'slow' | 'standard' | 'fast'

/** Livello di attività, allenamenti inclusi (colonna Job) */
export type ActivityCode = 'sedentario' | 'moderato' | 'attivo' | 'molto_attivo'

export type EnergyCardWarning = 'KcalBelowMinimum' | 'IdealWeightUnderweight'

export type EnergyCardMissing =
  | 'Measurement'
  | 'WeightKg'
  | 'IdealWeightKg'
  | 'HeightCm'
  | 'Sex'
  | 'Activity'
  | 'BirthDate'
  | 'AgeNotSupported'

/** Intervallo indicativo (YYYY-MM-DD) verso il peso ideale */
export interface WeightForecastDto {
  earliest: string
  latest: string
}

export interface EnergyCardDto {
  id: string
  computedAt: string
  weightKg: number
  idealWeightKg: number
  ageYears: number
  activityCode: ActivityCode
  activityFactor: number
  pace: EnergyPace
  /** Deficit applicato: 0 in mantenimento */
  deficitPct: number
  bmrKcal: number
  tdeeKcal: number
  kcal: number
  carbsG: number
  proteinG: number
  fiberG: number
  fatG: number
  forecast: WeightForecastDto | null
  warnings: EnergyCardWarning[]
}

/** Ultima scheda e dati che mancano per calcolarne una nuova */
export interface EnergyCardStateDto {
  card: EnergyCardDto | null
  missing: EnergyCardMissing[]
}
