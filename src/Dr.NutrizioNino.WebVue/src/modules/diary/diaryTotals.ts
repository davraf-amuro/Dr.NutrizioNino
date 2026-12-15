import type { DiaryTargetDto, DiaryTotalDto } from '@/Interfaces/diary/DiaryDto'
import { NUTRIENT_NAMES } from '@/modules/diary/diaryAnalysis'

export interface DiaryTotalRow {
  key: keyof DiaryTargetDto
  label: string
  unit: string
  total: number
  target: number | null
  percent: number | null
}

// Nutrienti mostrati con il confronto sul fabbisogno: nome in anagrafica, chiave del target
const TRACKED: { key: keyof DiaryTargetDto; nutrientName: string; label: string; unit: string }[] = [
  { key: 'kcal', nutrientName: NUTRIENT_NAMES.energy, label: 'Energia', unit: 'kcal' },
  { key: 'carbs', nutrientName: NUTRIENT_NAMES.carbs, label: 'Carboidrati', unit: 'g' },
  { key: 'protein', nutrientName: NUTRIENT_NAMES.protein, label: 'Proteine', unit: 'g' },
  { key: 'fat', nutrientName: NUTRIENT_NAMES.fat, label: 'Grassi', unit: 'g' }
]

export const buildTotalRows = (
  totals: DiaryTotalDto[],
  target: DiaryTargetDto | null
): DiaryTotalRow[] =>
  TRACKED.map((t) => {
    const total = totals.find((x) => x.name === t.nutrientName)?.total ?? 0
    const goal = target?.[t.key] ?? null
    return {
      key: t.key,
      label: t.label,
      unit: t.unit,
      total,
      target: goal,
      percent: goal ? Math.round((total / goal) * 100) : null
    }
  })

export const groupBySection = <T extends { sectionId: string | null }>(
  entries: T[],
  sectionOrder: { id: string; name: string }[]
): { id: string | null; name: string; entries: T[] }[] => {
  const groups = sectionOrder.map((s) => ({
    id: s.id as string | null,
    name: s.name,
    entries: entries.filter((e) => e.sectionId === s.id)
  }))
  const known = new Set(sectionOrder.map((s) => s.id))
  const others = entries.filter((e) => !e.sectionId || !known.has(e.sectionId))
  if (others.length) groups.push({ id: null, name: 'Senza sezione', entries: others })
  return groups.filter((g) => g.entries.length > 0)
}
