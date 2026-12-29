import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import type {
  DiaryAnalysisDayDto,
  DiaryAnalysisDto,
  DiaryAnalysisNutrientDto
} from '@/Interfaces/diary/DiaryAnalysisDto'

// Nomi in anagrafica dei nutrienti chiave: fonte unica nel frontend (usata anche da diaryTotals.ts), come
// FoodDraftCalculator.NutrientNames nel backend
export const NUTRIENT_NAMES = {
  energy: 'Energia',
  protein: 'Proteine',
  carbs: 'Carboidrati',
  fat: 'Grassi',
  fiber: 'Fibre',
  sugars: 'Zuccheri',
  salt: 'Sale'
} as const

// Fattori energetici per grammo (Reg. UE 1169/2011): proteine 4, carboidrati 4, grassi 9 kcal/g
export const KCAL_PER_GRAM = { protein: 4, carbs: 4, fat: 9 } as const

// Fascia di tolleranza attorno al obiettivo impostato per "dentro" (±10%)
export const TARGET_BAND = 0.1

// Barre di progresso verso l'obiettivo: tetto della barra (%), altezze in px, unità delle kcal
export const PROGRESS_MAX_PERCENT = 100
export const PROGRESS_HEIGHT_PX = { compact: 6, regular: 8 } as const
export const KCAL_UNIT = 'kcal'
export const GRAM_UNIT = 'g'

// Fascia ±TARGET_BAND sulla barra, in % della sua lunghezza: parte da 90% e oltre il 100% viene tagliata
export const BAND_START_PERCENT = (1 - TARGET_BAND) * 100
export const BAND_VISIBLE_WIDTH_PERCENT = PROGRESS_MAX_PERCENT - BAND_START_PERCENT

// Sotto questa quota dell'obiettivo kcal un giorno è "probabilmente incompleto"
export const INCOMPLETE_KCAL_RATIO = 0.5

// Senza obiettivo kcal: un giorno con al più questi pasti è "probabilmente incompleto"
export const INCOMPLETE_MAX_MEALS_WITHOUT_TARGET = 1

export const DAYS_PER_WEEK_SHORTCUT = 7
export const DEFAULT_RANGE_DAYS = 30

export type TargetStatus = 'within' | 'below' | 'above'

export type TargetKey = keyof DiaryTargetDto

export interface MacroPercents {
  protein: number
  carbs: number
  fat: number
}

export interface NutrientStats {
  mean: number
  min: number
  max: number
}

export const roundOne = (value: number): number => Math.round(value * 10) / 10

export const formatNumber = (value: number): string => String(roundOne(value))

// % di ciascun macro sulla somma delle kcal dai macro (non sulle kcal dichiarate); null se la somma è 0
export const macroPercents = (protein: number, carbs: number, fat: number): MacroPercents | null => {
  const p = protein * KCAL_PER_GRAM.protein
  const c = carbs * KCAL_PER_GRAM.carbs
  const f = fat * KCAL_PER_GRAM.fat
  const sum = p + c + f
  if (sum <= 0) return null
  return { protein: (p / sum) * 100, carbs: (c / sum) * 100, fat: (f / sum) * 100 }
}

export const proteinPer100Kcal = (protein: number, kcal: number): number | null =>
  kcal > 0 ? (protein / kcal) * 100 : null

export const percentOfTarget = (value: number, target: number | null | undefined): number | null =>
  target ? Math.round((value / target) * 100) : null

// Dentro/sotto/sopra con fascia ±TARGET_BAND; null se l'obiettivo non è impostato
export const classifyAgainstTarget = (
  value: number,
  target: number | null | undefined
): TargetStatus | null => {
  if (!target) return null
  if (value < target * (1 - TARGET_BAND)) return 'below'
  if (value > target * (1 + TARGET_BAND)) return 'above'
  return 'within'
}

export const isProbablyIncomplete = (
  kcal: number,
  mealCount: number,
  targetKcal: number | null | undefined
): boolean =>
  targetKcal
    ? kcal < targetKcal * INCOMPLETE_KCAL_RATIO
    : mealCount <= INCOMPLETE_MAX_MEALS_WITHOUT_TARGET

// Media/min/max; null se non ci sono valori
export const computeStats = (values: number[]): NutrientStats | null => {
  if (!values.length) return null
  const sum = values.reduce((a, b) => a + b, 0)
  return { mean: sum / values.length, min: Math.min(...values), max: Math.max(...values) }
}

export const nutrientIdByName = (
  nutrients: DiaryAnalysisNutrientDto[],
  name: string
): string | null => nutrients.find((n) => n.name === name)?.nutrientId ?? null

export const dayTotal = (day: DiaryAnalysisDayDto, nutrientId: string): number =>
  day.totals.find((t) => t.nutrientId === nutrientId)?.total ?? 0

export const sectionTotal = (
  section: DiaryAnalysisDayDto['sections'][number],
  nutrientId: string
): number => section.values.find((v) => v.nutrientId === nutrientId)?.total ?? 0

export const isEmptyDay = (day: DiaryAnalysisDayDto): boolean => day.entryCount <= 0

// Chiave dell'obiettivo per i nutrienti che lo prevedono (solo kcal, P, C, G)
export const targetKeyForName = (name: string): TargetKey | null => {
  switch (name) {
    case NUTRIENT_NAMES.energy:
      return 'kcal'
    case NUTRIENT_NAMES.protein:
      return 'protein'
    case NUTRIENT_NAMES.carbs:
      return 'carbs'
    case NUTRIENT_NAMES.fat:
      return 'fat'
    default:
      return null
  }
}

export interface ComparisonDay {
  day: string
  empty: boolean
  incomplete: boolean
  unresolvedCount: number
  mealCount: number
  /** nutrientId → totale */
  values: Record<string, number>
}

export const buildComparisonDays = (
  analysis: DiaryAnalysisDto,
  nutrients: DiaryAnalysisNutrientDto[] = analysis.nutrients
): ComparisonDay[] => {
  const energyId = nutrientIdByName(nutrients, NUTRIENT_NAMES.energy)
  const targetKcal = analysis.target?.kcal ?? null
  return [...analysis.days]
    .sort((a, b) => a.day.localeCompare(b.day))
    .map((d) => {
      const values: Record<string, number> = {}
      for (const n of nutrients) values[n.nutrientId] = dayTotal(d, n.nutrientId)
      const kcal = energyId ? (values[energyId] ?? 0) : 0
      const empty = isEmptyDay(d)
      return {
        day: d.day,
        empty,
        incomplete: !empty && isProbablyIncomplete(kcal, d.sections.length, targetKcal),
        unresolvedCount: d.unresolvedCount,
        mealCount: d.sections.length,
        values
      }
    })
}

// Giorni che entrano nelle statistiche: non vuoti, e (se richiesto) non probabilmente incompleti
export const daysForStats = (days: ComparisonDay[], excludeIncomplete: boolean): ComparisonDay[] =>
  days.filter((d) => !d.empty && !(excludeIncomplete && d.incomplete))

export const statsForNutrient = (days: ComparisonDay[], nutrientId: string): NutrientStats | null =>
  computeStats(days.map((d) => d.values[nutrientId] ?? 0))

export interface TargetTally {
  within: number
  below: number
  above: number
  evaluated: number
}

// Conteggio dei giorni dentro/sotto/sopra l'obiettivo; null se l'obiettivo non è impostato
export const tallyAgainstTarget = (
  days: ComparisonDay[],
  nutrientId: string,
  target: number | null | undefined
): TargetTally | null => {
  if (!target) return null
  const tally: TargetTally = { within: 0, below: 0, above: 0, evaluated: 0 }
  for (const d of days) {
    const status = classifyAgainstTarget(d.values[nutrientId] ?? 0, target)
    if (!status) continue
    tally[status] += 1
    tally.evaluated += 1
  }
  return tally
}

export const statusLabel = (status: TargetStatus): string => {
  switch (status) {
    case 'within':
      return 'dentro il obiettivo impostato'
    case 'below':
      return 'sotto il obiettivo impostato'
    case 'above':
      return 'sopra il obiettivo impostato'
  }
}

// Gli ultimi N giorni con voci (le chiavi sono YYYY-MM-DD, ordinabili come stringhe)
export const lastDaysWithEntries = (days: string[], count: number): string[] =>
  [...days].sort((a, b) => b.localeCompare(a)).slice(0, count).sort((a, b) => a.localeCompare(b))

// Palette ciclica per pasti e serie dei grafici (neutra, senza semantica di stato)
export const CHART_COLORS = [
  '#4e79a7', '#f28e2b', '#76b7b2', '#b07aa1', '#9c755f',
  '#edc948', '#59a14f', '#ff9da7', '#bab0ac', '#e15759'
] as const

export const TARGET_LINE_COLOR = '#666666'

export const chartColor = (index: number): string => CHART_COLORS[index % CHART_COLORS.length]

// Etichetta breve it-IT (es. "lun 14/12") per una chiave YYYY-MM-DD
export const shortDayLabel = (day: string): string => {
  const [y, m, d] = day.split('-').map(Number)
  return new Date(y, m - 1, d).toLocaleDateString('it-IT', {
    weekday: 'short',
    day: '2-digit',
    month: '2-digit'
  })
}

export const longDayLabel = (day: string): string => {
  const [y, m, d] = day.split('-').map(Number)
  return new Date(y, m - 1, d).toLocaleDateString('it-IT', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  })
}
