import { computed, ref } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { shiftDayKey, todayKey } from '@/core/utils/dayKey'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import { getDiaryDays } from '@/modules/diary/api/diaryAnalysis.api'
import { DEFAULT_RANGE_DAYS } from '@/modules/diary/diaryAnalysis'

// Limite dell'API su GET diary/days
export const MAX_RANGE_DAYS = 366

// Lista delle giornate con voci, dal più recente
export const useDiaryDays = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const to = ref(todayKey())
  const from = ref(shiftDayKey(to.value, -(DEFAULT_RANGE_DAYS - 1)))
  const summaries = ref<DiaryDaySummaryDto[]>([])
  const target = ref<DiaryTargetDto | null>(null)

  const sortedDays = computed(() =>
    [...summaries.value].sort((a, b) => b.day.localeCompare(a.day))
  )

  const loadDays = async () => {
    const requestedFrom = from.value
    const requestedTo = to.value
    const result = await run(() => getDiaryDays(requestedFrom, requestedTo))
    // Risposta scartata se nel frattempo l'intervallo è cambiato
    if (!result || requestedFrom !== from.value || requestedTo !== to.value) return
    summaries.value = result.days
    target.value = result.target
  }

  const setRange = async (newFrom: string, newTo: string) => {
    from.value = newFrom
    to.value = newTo
    await loadDays()
  }

  return { from, to, sortedDays, target, isLoading, errorMessage, loadDays, setRange }
}
