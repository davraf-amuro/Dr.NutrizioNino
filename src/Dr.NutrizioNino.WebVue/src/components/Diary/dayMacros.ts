import type { MacroKey } from '@/core/theme/macros'

/** Macro delle barre: etichetta e chiave, uguale nel riepilogo del giorno e nell'obiettivo. */
export const DAY_MACROS = [
  { label: 'Carboidrati', key: 'carbs' },
  { label: 'Proteine', key: 'protein' },
  { label: 'Grassi', key: 'fat' }
] as const satisfies readonly { label: string; key: MacroKey }[]
