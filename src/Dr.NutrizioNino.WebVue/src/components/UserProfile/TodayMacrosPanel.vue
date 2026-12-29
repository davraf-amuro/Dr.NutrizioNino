<template>
  <n-card title="Oggi" size="large" class="today-panel">
    <template #header-extra>
      <router-link :to="{ name: 'diary' }">Apri il diario</router-link>
    </template>

    <n-space vertical size="medium">
      <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
        {{ errorMessage }}
      </n-alert>

      <n-spin v-else-if="isLoading" size="small" />

      <template v-else>
        <MacroProgress
          v-for="m in macros"
          :key="m.label"
          :label="m.label"
          :value="m.value"
          :target="m.target"
          :unit="m.unit"
        />

        <n-text v-if="!hasTarget" depth="3">
          Obiettivo non impostato: compila «Obiettivo giornaliero» o usa la scheda.
        </n-text>
        <n-text v-if="summary && summary.unresolvedCount > 0" depth="3">
          Totali sottostimati: alcune voci sono ancora provvisorie.
        </n-text>
      </template>
    </n-space>
  </n-card>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { NAlert, NCard, NSpace, NSpin, NText } from 'naive-ui'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import { todayKey } from '@/core/utils/dayKey'
import { getDiaryDays } from '@/modules/diary/api/diaryAnalysis.api'
import { GRAM_UNIT, KCAL_UNIT } from '@/modules/diary/diaryAnalysis'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'

// Obiettivo salvato passato dalla pagina: si aggiorna senza ricaricare i totali
const props = defineProps<{ target: DiaryTargetDto | null }>()

const summary = ref<DiaryDaySummaryDto | null>(null)
const isLoading = ref(true)
const errorMessage = ref<string | null>(null)

const hasTarget = computed(() =>
  Boolean(props.target && (props.target.kcal || props.target.carbs || props.target.protein || props.target.fat))
)

const macros = computed(() => [
  { label: 'Kcal', value: summary.value?.kcal ?? 0, target: props.target?.kcal, unit: KCAL_UNIT },
  { label: 'Carboidrati', value: summary.value?.carbs ?? 0, target: props.target?.carbs, unit: GRAM_UNIT },
  { label: 'Proteine', value: summary.value?.protein ?? 0, target: props.target?.protein, unit: GRAM_UNIT },
  { label: 'Grassi', value: summary.value?.fat ?? 0, target: props.target?.fat, unit: GRAM_UNIT }
])

onMounted(async () => {
  // Totali della sola giornata di oggi: nessuna voce = giornata vuota, barre a zero
  const today = todayKey()
  try {
    const result = await getDiaryDays(today, today)
    summary.value = result.days.find((d) => d.day === today) ?? null
  } catch {
    errorMessage.value = 'Errore nel caricamento dei totali di oggi'
  } finally {
    isLoading.value = false
  }
})
</script>

<style scoped>
.today-panel {
  height: 100%;
}
</style>
