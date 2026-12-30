<template>
  <n-card size="medium" class="day-summary">
    <SectionHeader :title="title" :subtitle="longDayLabel(summary.day)">
      <template #actions><slot name="actions" /></template>
    </SectionHeader>

    <div class="day-summary__body">
      <div class="day-summary__energy">
        <p class="day-summary__kcal num">
          {{ Math.round(summary.kcal) }}
          <small>{{ kcalTarget ? `/ ${Math.round(kcalTarget)} ${KCAL_UNIT}` : KCAL_UNIT }}</small>
        </p>
        <p v-if="balanceText" class="day-summary__balance num">{{ balanceText }}</p>
        <n-text v-else depth="3">
          Obiettivo non impostato —
          <RouterLink to="/profile">imposta il tuo obiettivo</RouterLink>
        </n-text>
        <MacroProgress
          v-if="kcalTarget"
          label="Kcal"
          :value="summary.kcal"
          :target="kcalTarget"
          :range="target?.ranges.kcal"
          :in-progress="inProgress"
          :unit="KCAL_UNIT"
          macro="energy"
        />
      </div>

      <div class="day-summary__macros">
        <MacroProgress
          v-for="m in DAY_MACROS"
          :key="m.key"
          :label="m.label"
          :value="summary[m.key]"
          :target="target?.[m.key]"
          :range="target?.ranges[m.key]"
          :in-progress="inProgress"
          :unit="m.unit"
          :macro="m.macro"
        />
      </div>
    </div>

    <n-text v-if="summary.unresolvedCount > 0" depth="3" class="day-summary__note">
      Totali sottostimati: {{ summary.unresolvedCount }}
      {{ summary.unresolvedCount === 1 ? 'voce provvisoria' : 'voci provvisorie' }} senza valori.
    </n-text>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { NCard, NText } from 'naive-ui'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import { DAY_MACROS } from '@/components/Diary/dayMacros'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import { todayKey } from '@/core/utils/dayKey'
import { KCAL_UNIT, longDayLabel } from '@/modules/diary/diaryAnalysis'

const props = defineProps<{
  title: string
  summary: DiaryDaySummaryDto
}>()

// Obiettivo valido nel giorno mostrato, non quello di oggi
const target = computed(() => props.summary.target)
const inProgress = computed(() => props.summary.day >= todayKey())

const kcalTarget = computed(() => target.value?.kcal || null)

// Residue = obiettivo - consumate; un superamento è scritto per esteso, non come numero negativo
const balanceText = computed(() => {
  if (!kcalTarget.value) return null
  const remaining = Math.round(kcalTarget.value) - Math.round(props.summary.kcal)
  return remaining >= 0
    ? `${remaining} ${KCAL_UNIT} residue`
    : `${-remaining} ${KCAL_UNIT} oltre l'obiettivo`
})
</script>

<style scoped>
.day-summary__body {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 280px), 1fr));
  gap: var(--nutri-space-3) var(--nutri-space-4);
  margin-top: var(--nutri-space-4);
}

.day-summary__energy,
.day-summary__macros {
  display: flex;
  flex-direction: column;
  justify-content: center;
  gap: var(--nutri-space-3);
  min-width: 0;
}

.day-summary__energy {
  gap: var(--nutri-space-1);
}

.day-summary__kcal {
  font-size: 36px;
  font-weight: 650;
  line-height: 1.15;
}

.day-summary__kcal small {
  color: var(--c-ink-muted);
  font-size: 16px;
  font-weight: 500;
}

.day-summary__balance {
  font-weight: 600;
}

.day-summary__note {
  display: block;
  margin-top: var(--nutri-space-3);
  font-size: 13px;
}
</style>
