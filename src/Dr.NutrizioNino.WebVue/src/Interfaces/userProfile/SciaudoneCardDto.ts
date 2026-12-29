/** Codici degli avvisi non bloccanti della scheda (SciaudoneCardWarning nel backend) */
export type SciaudoneCardWarning = 'FatBelowKcalShare' | 'FatBelowGramsPerKg'

/** Scheda Sciaudone calcolata da una misurazione: stima generica, non una prescrizione nutrizionale. */
export interface SciaudoneCardDto {
  id: string
  profileEntryId: string
  computedAt: string
  weightKg: number
  idealWeightKg: number
  kcal: number
  proteinG: number
  fatG: number
  fiberG: number
  /** Carboidrati con la formula originale (kcal − 990) / 4 */
  carbsG: number
  /** Carboidrati a quota residua (kcal − 4P − 9F) / 4; null sulle schede calcolate prima della versione 2 */
  carbsResidualG: number | null
  formulaVersion: number
  /** g/kg di peso attuale dei carboidrati (quota residua se disponibile): informativo */
  carbsGPerKg: number | null
  fatGPerKg: number | null
  /** Quota delle kcal dai grassi, 0–1 */
  fatKcalShare: number | null
  warnings: SciaudoneCardWarning[]
}
