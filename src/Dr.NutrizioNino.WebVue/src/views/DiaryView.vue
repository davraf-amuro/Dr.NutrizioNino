<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { NButton, NCard, NDatePicker, useMessage } from 'naive-ui'
import DaySummaryCard from '@/components/Diary/DaySummaryCard.vue'
import DiaryDayDetail from '@/components/Diary/DiaryDayDetail.vue'
import DiaryDaysList from '@/components/Diary/DiaryDaysList.vue'
import EmptyState from '@/components/shared/EmptyState.vue'
import ErrorState from '@/components/shared/ErrorState.vue'
import LoadingState from '@/components/shared/LoadingState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import { parseDayKey, toDayKey, todayKey } from '@/core/utils/dayKey'
import { MAX_RANGE_DAYS, useDiaryDays } from '@/modules/diary/composables/useDiaryDays'

const MS_PER_DAY = 86_400_000
const DAY_KEY_PATTERN = /^\d{4}-\d{2}-\d{2}$/

const route = useRoute()
const router = useRouter()
const message = useMessage()
const { from, to, sortedDays, target, isLoading, errorMessage, loadDays, setRange } = useDiaryDays()

// Link da altre pagine (es. Dashboard): /diary?day=YYYY-MM-DD apre la giornata; date inesistenti ignorate
const dayFromQuery = (): string | null => {
  const { day } = route.query
  if (typeof day !== 'string' || !DAY_KEY_PATTERN.test(day)) return null
  return toDayKey(parseDayKey(day)) === day ? day : null
}

const currentDay = ref<string | null>(dayFromQuery())
const showNew = ref(false)
const latestDay = computed(() => sortedDays.value[0] ?? null)
const newDay = ref<number>(parseDayKey(todayKey()).getTime())

const rangeValue = (): [number, number] => [
  parseDayKey(from.value).getTime(),
  parseDayKey(to.value).getTime()
]

const handleRange = async (value: [number, number] | null) => {
  if (!value) return
  const [start, end] = value
  if ((end - start) / MS_PER_DAY + 1 > MAX_RANGE_DAYS) {
    message.warning(`L'intervallo può coprire al massimo ${MAX_RANGE_DAYS} giorni.`)
    return
  }
  await setRange(toDayKey(new Date(start)), toDayKey(new Date(end)))
}

const openDay = (day: string) => {
  currentDay.value = day
  showNew.value = false
}

const handleOpenNew = () => {
  if (newDay.value) openDay(toDayKey(new Date(newDay.value)))
}

const handleClose = async () => {
  currentDay.value = null
  await loadDays()
}

onMounted(async () => {
  if (route.query.day !== undefined) await router.replace({ path: route.path, query: {} })
  await loadDays()
})
</script>

<template>
  <div class="page">
    <PageHeader title="Diario" subtitle="Calorie e macronutrienti giorno per giorno">
      <template #actions>
        <n-button v-if="!currentDay && !showNew" type="primary" @click="showNew = true">
          Nuova giornata
        </n-button>
        <router-link :to="{ name: 'diary-analysis' }" custom v-slot="{ navigate }">
          <n-button secondary @click="navigate">Analisi</n-button>
        </router-link>
      </template>
    </PageHeader>

    <DiaryDayDetail v-if="currentDay" :key="currentDay" :initial-day="currentDay" @close="handleClose" />

    <template v-else>
      <n-card v-if="showNew" title="Nuova giornata" size="small">
        <div class="toolbar">
          <n-date-picker
            v-model:value="newDay"
            type="date"
            format="dd/MM/yyyy"
            aria-label="Scegli la giornata da aprire"
          />
          <n-button type="primary" :disabled="!newDay" @click="handleOpenNew">Apri</n-button>
          <n-button @click="showNew = false">Annulla</n-button>
        </div>
      </n-card>

      <div class="toolbar">
        <span class="range-label">Intervallo</span>
        <n-date-picker
          :value="rangeValue()"
          type="daterange"
          format="dd/MM/yyyy"
          :update-value-on-close="true"
          class="range-picker"
          aria-label="Intervallo di giorni da mostrare"
          @update:value="handleRange"
        />
      </div>

      <ErrorState v-if="errorMessage" :message="errorMessage" retryable @retry="loadDays" />
      <LoadingState v-if="isLoading" />

      <template v-if="latestDay">
        <DaySummaryCard title="Ultima giornata registrata" :summary="latestDay" :target="target">
          <template #actions>
            <n-button secondary @click="openDay(latestDay.day)">Apri giornata</n-button>
          </template>
        </DaySummaryCard>
        <DiaryDaysList :days="sortedDays" :target="target" @open="openDay" />
      </template>
      <EmptyState
        v-else-if="!isLoading && !errorMessage"
        title="Nessuna giornata nell'intervallo scelto."
        description="Cambia le date oppure registra una nuova giornata."
        icon="diary"
      >
        <n-button type="primary" @click="showNew = true">Nuova giornata</n-button>
      </EmptyState>
    </template>
  </div>
</template>

<style scoped>
.range-label {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.range-picker {
  width: 280px;
  max-width: 100%;
}
</style>
