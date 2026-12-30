import { computed } from 'vue'
import { shiftDayKey, todayKey } from '@/core/utils/dayKey'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import { useDiaryDays } from '@/modules/diary/composables/useDiaryDays'
import {
  DAYS_PER_WEEK_SHORTCUT,
  computeStats,
  isProbablyIncomplete
} from '@/modules/diary/diaryAnalysis'

const RECENT_DAYS = 5

export interface WeekDay {
  day: string
  /** null = nessuna voce registrata: non equivale a 0 kcal */
  kcal: number | null
  /** Obiettivo valido in quel giorno; null per i giorni passati senza voci, di cui non è noto */
  kcalTarget: number | null
}

export interface RecentDay extends DiaryDaySummaryDto {
  incomplete: boolean
}

// Vista d'insieme sui giorni del diario (intervallo predefinito di useDiaryDays, fino a oggi)
export const useDashboard = () => {
  const { sortedDays, target, isLoading, errorMessage, loadDays } = useDiaryDays()
  const today = todayKey()

  const todaySummary = computed(() => sortedDays.value.find((d) => d.day === today) ?? null)

  const week = computed<WeekDay[]>(() =>
    Array.from({ length: DAYS_PER_WEEK_SHORTCUT }, (_, i) => {
      const day = shiftDayKey(today, i - (DAYS_PER_WEEK_SHORTCUT - 1))
      const summary = sortedDays.value.find((d) => d.day === day)
      return { day, kcal: summary?.kcal ?? null, kcalTarget: (day === today ? target.value : summary?.target)?.kcal ?? null }
    })
  )

  const weekKcal = computed(() => week.value.flatMap((d) => (d.kcal === null ? [] : [d.kcal])))
  const weekMean = computed(() => computeStats(weekKcal.value)?.mean ?? null)

  // Oggi è ancora in corso: non viene mai segnalato come incompleto
  const withStatus = computed<RecentDay[]>(() =>
    sortedDays.value.map((d) => ({
      ...d,
      incomplete: d.day !== today && isProbablyIncomplete(d.kcal, d.mealCount, d.target?.kcal)
    }))
  )
  const recentDays = computed(() => withStatus.value.slice(0, RECENT_DAYS))
  const incompleteCount = computed(() => withStatus.value.filter((d) => d.incomplete).length)

  return {
    today,
    todaySummary,
    week,
    weekRecorded: computed(() => weekKcal.value.length),
    weekMean,
    recordedCount: computed(() => sortedDays.value.length),
    incompleteCount,
    recentDays,
    target,
    isLoading,
    errorMessage,
    loadDays
  }
}
