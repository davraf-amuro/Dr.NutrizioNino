import { themeTokens } from '@/core/theme/themeTokens'

/** Energia e macronutrienti: ogni sezione dell'app usa il colore associato qui. */
export type MacroKey = 'energy' | 'carbs' | 'protein' | 'fiber' | 'fat'

export const macroColor = (macro: MacroKey): string => themeTokens.value[macro]

export const macroCssColor = (macro: MacroKey): string => `var(--c-nutri-${macro})`
