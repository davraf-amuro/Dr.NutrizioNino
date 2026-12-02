import { computed, ref } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { shiftDayKey, todayKey } from '@/core/utils/dayKey'
import type {
  CreateDiaryEntryRequest,
  DiaryEntryDto,
  DiaryTotalsDto,
  UpdateDiaryEntryRequest
} from '@/Interfaces/diary/DiaryDto'
import type { SimulationSectionDto } from '@/Interfaces/sectionConfigs/SectionConfigDto'
import { sectionConfigsApi } from '@/modules/sectionConfigs/api/sectionConfigs.api'
import {
  createDiaryEntry,
  deleteDiaryEntry,
  getDiaryEntries,
  getDiaryTotals,
  getUnresolvedEntries,
  updateDiaryEntry
} from '@/modules/diary/api/diary.api'
import { buildTotalRows, groupBySection } from '@/modules/diary/diaryTotals'

export const useDiary = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const day = ref(todayKey())
  const entries = ref<DiaryEntryDto[]>([])
  const unresolved = ref<DiaryEntryDto[]>([])
  const totals = ref<DiaryTotalsDto | null>(null)
  const sections = ref<SimulationSectionDto[]>([])

  const groups = computed(() => groupBySection(entries.value, sections.value))
  const totalRows = computed(() =>
    buildTotalRows(totals.value?.totals ?? [], totals.value?.target ?? null)
  )

  const loadSections = async () => {
    const result = await run(() => sectionConfigsApi.getActive())
    if (result) sections.value = [...result].sort((a, b) => a.displayOrder - b.displayOrder)
  }

  const loadDay = async () => {
    const requested = day.value
    const result = await run(() =>
      Promise.all([getDiaryEntries(requested), getDiaryTotals(requested)])
    )
    // Risposta scartata se nel frattempo l'utente ha cambiato giorno
    if (result && requested === day.value) {
      entries.value = result[0]
      totals.value = result[1]
    }
  }

  const loadUnresolved = async () => {
    const result = await run(() => getUnresolvedEntries())
    if (result) unresolved.value = result
  }

  const refresh = async () => {
    await Promise.all([loadDay(), loadUnresolved()])
  }

  const setDay = async (value: string) => {
    day.value = value
    await loadDay()
  }

  const shiftDay = (delta: number) => setDay(shiftDayKey(day.value, delta))

  const mutate = async (operation: () => Promise<void>): Promise<boolean> => {
    const done = await run(async () => {
      await operation()
      return true
    })
    if (!done) return false
    await refresh()
    return true
  }

  const addEntry = (request: CreateDiaryEntryRequest) => mutate(() => createDiaryEntry(request))
  const editEntry = (id: string, request: UpdateDiaryEntryRequest) =>
    mutate(() => updateDiaryEntry(id, request))
  const removeEntry = (id: string) => mutate(() => deleteDiaryEntry(id))
  const reconcile = (id: string, foodId: string) => editEntry(id, { foodId })

  return {
    day,
    entries,
    unresolved,
    totals,
    sections,
    groups,
    totalRows,
    isLoading,
    errorMessage,
    loadSections,
    loadDay,
    loadUnresolved,
    refresh,
    setDay,
    shiftDay,
    addEntry,
    editEntry,
    removeEntry,
    reconcile
  }
}
