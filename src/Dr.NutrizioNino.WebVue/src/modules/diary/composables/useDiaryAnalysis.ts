import { computed, ref, watch } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { shiftDayKey, todayKey } from '@/core/utils/dayKey'
import {
  MAX_COMPARED_DAYS,
  type DiaryAnalysisDto,
  type DiaryDaySummaryDto
} from '@/Interfaces/diary/DiaryAnalysisDto'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import { getDiaryAnalysis, getDiaryDays } from '@/modules/diary/api/diaryAnalysis.api'
import {
  DAYS_PER_WEEK_SHORTCUT,
  DEFAULT_RANGE_DAYS,
  lastDaysWithEntries
} from '@/modules/diary/diaryAnalysis'

export const SELECTION_LIMIT_MESSAGE = `Puoi confrontare al massimo ${MAX_COMPARED_DAYS} giorni: deseleziona un giorno per sceglierne un altro.`

export const useDiaryAnalysis = () => {
  const daysState = useAsyncState()
  const analysisState = useAsyncState()

  const to = ref(todayKey())
  const from = ref(shiftDayKey(to.value, -(DEFAULT_RANGE_DAYS - 1)))
  const summaries = ref<DiaryDaySummaryDto[]>([])
  const target = ref<DiaryTargetDto | null>(null)
  const selected = ref<string[]>([])
  const analysis = ref<DiaryAnalysisDto | null>(null)
  const limitMessage = ref<string | null>(null)

  const isLoading = computed(() => daysState.isLoading.value || analysisState.isLoading.value)
  const errorMessage = computed(() => daysState.errorMessage.value ?? analysisState.errorMessage.value)
  const sortedSummaries = computed(() =>
    [...summaries.value].sort((a, b) => b.day.localeCompare(a.day))
  )

  const loadDays = async () => {
    const requestedFrom = from.value
    const requestedTo = to.value
    const result = await daysState.run(() => getDiaryDays(requestedFrom, requestedTo))
    // Risposta scartata se nel frattempo l'intervallo è cambiato
    if (!result || requestedFrom !== from.value || requestedTo !== to.value) return
    summaries.value = result.days
    target.value = result.target
    const available = new Set(result.days.map((d) => d.day))
    selected.value = selected.value.filter((d) => available.has(d))
  }

  const setRange = async (newFrom: string, newTo: string) => {
    from.value = newFrom
    to.value = newTo
    await loadDays()
  }

  const loadAnalysis = async () => {
    const requested = [...selected.value]
    if (!requested.length) {
      analysis.value = null
      return
    }
    const result = await analysisState.run(() => getDiaryAnalysis(requested))
    // Risposta scartata se nel frattempo la selezione è cambiata
    if (result && requested.join() === selected.value.join()) analysis.value = result
  }

  // Selezione ordinata cronologicamente; oltre il limite blocca e imposta il messaggio
  const toggleDay = (day: string): boolean => {
    limitMessage.value = null
    if (selected.value.includes(day)) {
      selected.value = selected.value.filter((d) => d !== day)
      return true
    }
    if (selected.value.length >= MAX_COMPARED_DAYS) {
      limitMessage.value = SELECTION_LIMIT_MESSAGE
      return false
    }
    selected.value = [...selected.value, day].sort((a, b) => a.localeCompare(b))
    return true
  }

  const selectLastWeek = () => {
    limitMessage.value = null
    selected.value = lastDaysWithEntries(
      summaries.value.map((d) => d.day),
      DAYS_PER_WEEK_SHORTCUT
    )
  }

  const clearSelection = () => {
    limitMessage.value = null
    selected.value = []
  }

  watch(selected, () => {
    void loadAnalysis()
  })

  return {
    from,
    to,
    summaries: sortedSummaries,
    target,
    selected,
    analysis,
    limitMessage,
    isLoading,
    errorMessage,
    loadDays,
    setRange,
    toggleDay,
    selectLastWeek,
    clearSelection
  }
}
