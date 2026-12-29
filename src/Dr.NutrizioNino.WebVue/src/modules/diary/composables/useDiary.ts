import { computed, ref } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { shiftDayKey, todayKey } from '@/core/utils/dayKey'
import type {
  CreateDiaryEntryRequest,
  DiaryDayDetailDto,
  DiaryEntryDto,
  UpdateDiaryEntryRequest
} from '@/Interfaces/diary/DiaryDto'
import type { SimulationSectionDto } from '@/Interfaces/sectionConfigs/SectionConfigDto'
import { sectionConfigsApi } from '@/modules/sectionConfigs/api/sectionConfigs.api'
import {
  createDiaryEntry,
  deleteDiaryEntry,
  getDiaryDay,
  getUnresolvedEntries,
  updateDiaryEntry
} from '@/modules/diary/api/diary.api'
import { buildValueMap, groupBySection, isProvisional } from '@/modules/diary/diaryTotals'

export const useDiary = (initialDay: string = todayKey()) => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const day = ref(initialDay)
  const detail = ref<DiaryDayDetailDto | null>(null)
  const unresolved = ref<DiaryEntryDto[]>([])
  const sections = ref<SimulationSectionDto[]>([])

  const entries = computed(() => detail.value?.entries ?? [])
  const nutrients = computed(() =>
    [...(detail.value?.nutrients ?? [])].sort((a, b) => a.order - b.order)
  )
  const target = computed(() => detail.value?.target ?? null)
  const valueMap = computed(() => buildValueMap(detail.value?.values ?? []))
  const groups = computed(() => groupBySection(entries.value, sections.value))
  const provisionalCount = computed(() => entries.value.filter(isProvisional).length)

  const loadSections = async () => {
    const result = await run(() => sectionConfigsApi.getActive())
    if (result) sections.value = [...result].sort((a, b) => a.displayOrder - b.displayOrder)
  }

  const loadDay = async () => {
    const requested = day.value
    const result = await run(() => getDiaryDay(requested))
    // Risposta scartata se nel frattempo l'utente ha cambiato giorno
    if (result && requested === day.value) detail.value = result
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
    nutrients,
    target,
    valueMap,
    unresolved,
    sections,
    groups,
    provisionalCount,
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
