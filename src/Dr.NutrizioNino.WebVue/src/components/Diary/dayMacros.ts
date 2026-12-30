import type { MacroKey } from '@/core/theme/macros'
import {
  GRAM_UNIT,
  KCAL_UNIT,
  NUTRIENT_NAMES,
  type TargetKey
} from '@/modules/diary/diaryAnalysis'

export interface MacroBar {
  /** Campo nel riepilogo del giorno e nell'obiettivo. */
  key: TargetKey
  label: string
  /** Nome del nutriente in anagrafica. */
  name: string
  macro: MacroKey
  unit: string
}

/** Fonte unica di voci e ordine delle barre: Kcal, poi Carboidrati, Proteine, Fibre, Grassi. */
export const ENERGY_BAR: MacroBar = {
  key: 'kcal',
  label: 'Kcal',
  name: NUTRIENT_NAMES.energy,
  macro: 'energy',
  unit: KCAL_UNIT
}

export const DAY_MACROS: readonly MacroBar[] = [
  { key: 'carbs', label: 'Carboidrati', name: NUTRIENT_NAMES.carbs, macro: 'carbs', unit: GRAM_UNIT },
  { key: 'protein', label: 'Proteine', name: NUTRIENT_NAMES.protein, macro: 'protein', unit: GRAM_UNIT },
  { key: 'fiber', label: 'Fibre', name: NUTRIENT_NAMES.fiber, macro: 'fiber', unit: GRAM_UNIT },
  { key: 'fat', label: 'Grassi', name: NUTRIENT_NAMES.fat, macro: 'fat', unit: GRAM_UNIT }
]

export const ALL_BARS: readonly MacroBar[] = [ENERGY_BAR, ...DAY_MACROS]
