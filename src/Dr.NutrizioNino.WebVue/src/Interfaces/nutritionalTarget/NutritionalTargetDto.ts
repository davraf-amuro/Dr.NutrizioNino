/** Origine dell'obiettivo: inserito a mano oppure copiato dalla scheda Sciaudone */
export type NutritionalTargetSource = 'Manual' | 'Card'

export interface NutritionalTargetDto {
  kcalTarget: number | null
  carbsTarget: number | null
  proteinTarget: number | null
  fatTarget: number | null
  updatedAt: string
  source: NutritionalTargetSource
  sourceCardId: string | null
}

export interface SetNutritionalTargetRequest {
  kcalTarget: number | null
  carbsTarget: number | null
  proteinTarget: number | null
  fatTarget: number | null
}
