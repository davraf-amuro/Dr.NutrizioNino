import type {
  DiaryEntryDto,
  DiaryEntryNutrientValueDto,
  DiaryTargetDto
} from '@/Interfaces/diary/DiaryDto'
import { classifyAgainstRange, percentOfTarget, targetKeyForName } from '@/modules/diary/diaryAnalysis'

export const NO_SECTION_LABEL = 'Senza sezione'

export interface DiarySectionGroup {
  id: string | null
  name: string
  entries: DiaryEntryDto[]
}

/** entryId → (nutrientId → quantità) */
export type EntryValueMap = Map<string, Map<string, number>>

// Una voce è provvisoria se non ha né alimento né ricetta: non ha valori nutrizionali
export const isProvisional = (entry: DiaryEntryDto): boolean => !entry.foodId && !entry.recipeId

// Sezioni in ordine, solo con voci; in fondo "Senza sezione" per le voci con sezione assente o sconosciuta
export const groupBySection = (
  entries: DiaryEntryDto[],
  sectionOrder: { id: string; name: string }[]
): DiarySectionGroup[] => {
  const groups: DiarySectionGroup[] = sectionOrder.map((s) => ({
    id: s.id,
    name: s.name,
    entries: entries.filter((e) => e.sectionId === s.id)
  }))
  const known = new Set(sectionOrder.map((s) => s.id))
  const others = entries.filter((e) => !e.sectionId || !known.has(e.sectionId))
  if (others.length) groups.push({ id: null, name: NO_SECTION_LABEL, entries: others })
  return groups.filter((g) => g.entries.length > 0)
}

export const buildValueMap = (values: DiaryEntryNutrientValueDto[]): EntryValueMap => {
  const map: EntryValueMap = new Map()
  for (const v of values) {
    let inner = map.get(v.entryId)
    if (!inner) {
      inner = new Map()
      map.set(v.entryId, inner)
    }
    inner.set(v.nutrientId, v.quantity)
  }
  return map
}

export const entryValue = (map: EntryValueMap, entryId: string, nutrientId: string): number =>
  map.get(entryId)?.get(nutrientId) ?? 0

export const sectionNutrientTotal = (
  map: EntryValueMap,
  entries: DiaryEntryDto[],
  nutrientId: string
): number => entries.reduce((sum, e) => sum + entryValue(map, e.id, nutrientId), 0)

export const dayNutrientTotal = (
  map: EntryValueMap,
  groups: DiarySectionGroup[],
  nutrientId: string
): number => groups.reduce((sum, g) => sum + sectionNutrientTotal(map, g.entries, nutrientId), 0)

// Fabbisogno del nutriente (kcal, carboidrati, proteine, fibre, grassi); null se non mappato o non impostato
export const targetFor = (nutrientName: string, target: DiaryTargetDto | null): number | null => {
  const key = targetKeyForName(nutrientName)
  return key && target ? (target[key] ?? null) : null
}

export const hasAnyTarget = (target: DiaryTargetDto | null): boolean =>
  !!target && [target.kcal, target.carbs, target.protein, target.fiber, target.fat].some((v) => !!v)

export const targetPercent = (
  nutrientName: string,
  total: number,
  target: DiaryTargetDto | null
): number | null => percentOfTarget(total, targetFor(nutrientName, target))

// Freccia neutra (non colorata) fuori dal range; «sotto» solo a giornata conclusa
export const targetArrow = (
  nutrientName: string,
  total: number,
  target: DiaryTargetDto | null,
  inProgress: boolean
): string => {
  const key = targetKeyForName(nutrientName)
  const status = classifyAgainstRange(total, key ? target?.ranges[key] : null)
  if (status === 'above') return '▲'
  if (status === 'below' && !inProgress) return '▼'
  return ''
}
