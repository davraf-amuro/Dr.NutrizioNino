<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { NButton, NCard } from 'naive-ui'
import RecentDaysCard from '@/components/Dashboard/RecentDaysCard.vue'
import WeightCard from '@/components/Dashboard/WeightCard.vue'
import WeeklyKcalChart from '@/components/Dashboard/WeeklyKcalChart.vue'
import DaySummaryCard from '@/components/Diary/DaySummaryCard.vue'
import EmptyState from '@/components/shared/EmptyState.vue'
import ErrorState from '@/components/shared/ErrorState.vue'
import LoadingState from '@/components/shared/LoadingState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import StatCard from '@/components/shared/StatCard.vue'
import { useDashboard } from '@/modules/dashboard/composables/useDashboard'
import {
  DAYS_PER_WEEK_SHORTCUT,
  DEFAULT_RANGE_DAYS,
  KCAL_UNIT,
  longDayLabel
} from '@/modules/diary/diaryAnalysis'

const router = useRouter()
const {
  today,
  todaySummary,
  week,
  weekRecorded,
  weekMean,
  recordedCount,
  incompleteCount,
  recentDays,
  target,
  isLoading,
  errorMessage,
  loadDays
} = useDashboard()

const kcalTarget = computed(() => target.value?.kcal || null)
const periodHint = `ultimi ${DEFAULT_RANGE_DAYS} giorni`

const openToday = () => router.push({ path: '/diary', query: { day: today } })

onMounted(loadDays)
</script>

<template>
  <div class="page">
    <PageHeader title="Dashboard" :subtitle="`Oggi, ${longDayLabel(today)}`">
      <template #actions>
        <n-button type="primary" @click="openToday">Apri il diario di oggi</n-button>
      </template>
    </PageHeader>

    <ErrorState v-if="errorMessage" :message="errorMessage" retryable @retry="loadDays" />
    <LoadingState v-else-if="isLoading" />

    <template v-else>
      <DaySummaryCard v-if="todaySummary" title="Oggi" :summary="todaySummary" />
      <n-card v-else size="medium">
        <EmptyState
          title="Oggi non hai ancora registrato nulla."
          :description="
            kcalTarget
              ? `Il tuo obiettivo giornaliero è ${Math.round(kcalTarget)} ${KCAL_UNIT}.`
              : 'Non hai ancora impostato un obiettivo giornaliero.'
          "
          icon="diary"
        >
          <div class="toolbar">
            <n-button type="primary" @click="openToday">Registra la prima voce</n-button>
            <n-button v-if="!kcalTarget" secondary @click="router.push('/profile')">
              Imposta l'obiettivo
            </n-button>
          </div>
        </EmptyState>
      </n-card>

      <div v-if="recordedCount" class="stats">
        <StatCard
          v-if="weekMean !== null"
          label="Media giornaliera"
          :value="Math.round(weekMean)"
          :unit="KCAL_UNIT"
          :hint="`su ${weekRecorded} giorni con voci degli ultimi ${DAYS_PER_WEEK_SHORTCUT}, oggi compreso`"
        />
        <StatCard label="Giornate registrate" :value="recordedCount" :hint="periodHint" />
        <StatCard
          label="Probabilmente incomplete"
          :value="incompleteCount"
          :hint="`${periodHint}, oggi escluso`"
        />
      </div>

      <div class="columns">
        <WeeklyKcalChart v-if="weekRecorded" :days="week" :kcal-target="kcalTarget" />
        <WeightCard />
        <RecentDaysCard v-if="recentDays.length" :days="recentDays" />
        <n-card size="medium">
          <SectionHeader title="Ricette" subtitle="Consulta, crea o confronta le tue ricette" />
          <div class="toolbar shortcuts">
            <n-button secondary @click="router.push('/recipes')">Vai alle ricette</n-button>
            <n-button secondary @click="router.push('/recipes/compare')">Confronta ricette</n-button>
          </div>
        </n-card>
      </div>
    </template>
  </div>
</template>

<style scoped>
.stats {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 200px), 1fr));
  gap: var(--nutri-space-3);
}

.columns {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 400px), 1fr));
  align-items: start;
  gap: var(--nutri-space-3);
}

.shortcuts {
  margin-top: var(--nutri-space-3);
}
</style>
