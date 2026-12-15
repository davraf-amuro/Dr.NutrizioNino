<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import {
  NAlert,
  NButton,
  NCard,
  NDatePicker,
  NEmpty,
  NGi,
  NGrid,
  NRadioButton,
  NRadioGroup,
  NSpace,
  NSpin,
  NText
} from 'naive-ui'
import DayCard from '@/components/DiaryAnalysis/DayCard.vue'
import DayDetail from '@/components/DiaryAnalysis/DayDetail.vue'
import DaysComparison from '@/components/DiaryAnalysis/DaysComparison.vue'
import { parseDayKey, toDayKey } from '@/core/utils/dayKey'
import { MAX_COMPARED_DAYS } from '@/Interfaces/diary/DiaryAnalysisDto'
import { useDiaryAnalysis } from '@/modules/diary/composables/useDiaryAnalysis'
import { DAYS_PER_WEEK_SHORTCUT, shortDayLabel } from '@/modules/diary/diaryAnalysis'

const {
  from,
  to,
  summaries,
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
} = useDiaryAnalysis()

// n-date-picker lavora in timestamp locali: conversione da/verso chiave YYYY-MM-DD
const range = computed<[number, number]>(() => [
  parseDayKey(from.value).getTime(),
  parseDayKey(to.value).getTime()
])

const handleRange = (value: [number, number] | null) => {
  if (value) void setRange(toDayKey(new Date(value[0])), toDayKey(new Date(value[1])))
}

// Giorno mostrato nel dettaglio: uno dei selezionati (default l'ultimo selezionato)
const detailDay = ref<string | null>(null)
watch(
  selected,
  (days) => {
    if (!days.length) detailDay.value = null
    else if (!detailDay.value || !days.includes(detailDay.value)) detailDay.value = days[days.length - 1]
  },
  { immediate: true }
)

const detail = computed(
  () => analysis.value?.days.find((d) => d.day === detailDay.value) ?? null
)

onMounted(loadDays)
</script>

<template>
  <n-space vertical size="large" class="analysis-page">
    <n-card title="Analisi diario" size="large">
      <n-space vertical size="large">
        <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
          {{ errorMessage }}
        </n-alert>
        <n-alert v-if="limitMessage" type="info" :show-icon="true" :bordered="false">
          {{ limitMessage }}
        </n-alert>

        <n-space align="center" wrap>
          <n-date-picker
            type="daterange"
            :value="range"
            :is-date-disabled="(ts: number) => ts > Date.now()"
            aria-label="Intervallo di date"
            @update:value="handleRange"
          />
          <n-button secondary :disabled="!summaries.length" @click="selectLastWeek">
            Ultimi {{ DAYS_PER_WEEK_SHORTCUT }} giorni
          </n-button>
          <n-button quaternary :disabled="!selected.length" @click="clearSelection">
            Deseleziona tutto
          </n-button>
          <n-text depth="3">
            {{ selected.length }} di {{ MAX_COMPARED_DAYS }} giorni selezionati
          </n-text>
        </n-space>

        <n-spin :show="isLoading">
          <n-empty
            v-if="!summaries.length && !isLoading"
            description="Nessuna giornata con voci nell'intervallo scelto."
          />
          <n-grid v-else :cols="3" responsive="screen" item-responsive :x-gap="12" :y-gap="12">
            <n-gi v-for="s in summaries" :key="s.day" span="3 m:1">
              <DayCard
                :summary="s"
                :target="target"
                :selected="selected.includes(s.day)"
                @toggle="toggleDay"
              />
            </n-gi>
          </n-grid>
        </n-spin>
      </n-space>
    </n-card>

    <n-card v-if="selected.length && analysis" title="Dettaglio giornata" size="large">
      <n-space vertical size="medium">
        <n-radio-group v-model:value="detailDay" size="small">
          <n-radio-button v-for="d in selected" :key="d" :value="d">
            {{ shortDayLabel(d) }}
          </n-radio-button>
        </n-radio-group>
        <DayDetail v-if="detail" :day="detail" :nutrients="analysis.nutrients" />
      </n-space>
    </n-card>

    <n-card v-if="selected.length >= 2 && analysis" title="Confronto tra giorni" size="large">
      <DaysComparison :analysis="analysis" />
    </n-card>

    <n-text depth="3" class="analysis-page__note">
      Valori stimati dai dati inseriti, non costituiscono indicazione medica. Le percentuali di
      proteine, carboidrati e grassi sono calcolate sulle kcal dai macro (proteine 4, carboidrati 4,
      grassi 9 kcal/g, Reg. UE 1169/2011), non sulle kcal totali.
    </n-text>
  </n-space>
</template>

<style scoped>
.analysis-page__note {
  display: block;
  font-size: 12px;
}
</style>
