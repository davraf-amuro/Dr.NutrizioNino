<template>
  <n-card
    size="small"
    class="day-card"
    :class="{ 'day-card--selected': selected }"
    hoverable
    @click="emit('toggle', summary.day)"
  >
    <template #header>
      <n-checkbox
        :checked="selected"
        :aria-label="`Seleziona ${dayLabel}`"
        @click.stop
        @update:checked="emit('toggle', summary.day)"
      >
        <n-text strong class="day-card__date">{{ dayLabel }}</n-text>
      </n-checkbox>
    </template>

    <n-space vertical size="small">
      <div class="day-card__progress">
        <MacroProgress label="Kcal" :value="summary.kcal" :target="target?.kcal" :unit="KCAL_UNIT" macro="energy" />
        <MacroProgress label="Carboidrati" :value="summary.carbs" :target="target?.carbs" :unit="GRAM_UNIT" macro="carbs" />
        <MacroProgress label="Proteine" :value="summary.protein" :target="target?.protein" :unit="GRAM_UNIT" macro="protein" />
        <MacroProgress label="Grassi" :value="summary.fat" :target="target?.fat" :unit="GRAM_UNIT" macro="fat" />
      </div>

      <div class="day-card__macros">
        <div v-for="m in macros" :key="m.label">
          <n-text depth="3">{{ m.label }}</n-text>
          <div>
            {{ formatNumber(m.grams) }} g
            <n-text v-if="m.percent !== null" depth="3">({{ Math.round(m.percent) }}%)</n-text>
          </div>
        </div>
      </div>

      <div class="day-card__extra">
        <n-text depth="3">Fibre {{ formatNumber(summary.fiber) }} g</n-text>
        <n-text depth="3">Zuccheri {{ formatNumber(summary.sugars) }} g</n-text>
        <n-text depth="3">Sale {{ formatNumber(summary.salt) }} g</n-text>
        <n-text v-if="proteinDensity !== null" depth="3">
          Proteine {{ formatNumber(proteinDensity) }} g/100 kcal
        </n-text>
      </div>

      <n-text depth="3" class="day-card__counts">
        {{ summary.entryCount }} {{ summary.entryCount === 1 ? 'voce' : 'voci' }} ·
        {{ summary.mealCount }} {{ summary.mealCount === 1 ? 'pasto' : 'pasti' }}
      </n-text>

      <n-tag v-if="summary.unresolvedCount > 0" size="small" :bordered="true">
        {{ summary.unresolvedCount }}
        {{ summary.unresolvedCount === 1 ? 'voce provvisoria' : 'voci provvisorie' }}:
        totali sottostimati
      </n-tag>
    </n-space>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NCard, NCheckbox, NSpace, NTag, NText } from 'naive-ui'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import {
  formatNumber,
  GRAM_UNIT,
  KCAL_UNIT,
  longDayLabel,
  macroPercents,
  proteinPer100Kcal
} from '@/modules/diary/diaryAnalysis'


const props = defineProps<{
  summary: DiaryDaySummaryDto
  target: DiaryTargetDto | null
  selected: boolean
}>()

const emit = defineEmits<{ toggle: [day: string] }>()

const dayLabel = computed(() => longDayLabel(props.summary.day))
const proteinDensity = computed(() => proteinPer100Kcal(props.summary.protein, props.summary.kcal))
const percents = computed(() =>
  macroPercents(props.summary.protein, props.summary.carbs, props.summary.fat)
)

const macros = computed(() => [
  { label: 'Proteine', grams: props.summary.protein, percent: percents.value?.protein ?? null },
  { label: 'Carboidrati', grams: props.summary.carbs, percent: percents.value?.carbs ?? null },
  { label: 'Grassi', grams: props.summary.fat, percent: percents.value?.fat ?? null }
])
</script>

<style scoped>
.day-card {
  cursor: pointer;
  height: 100%;
}

.day-card--selected {
  border-color: var(--c-federal);
  box-shadow: 0 0 0 1px var(--c-federal);
}

.day-card__date {
  text-transform: capitalize;
}

.day-card__progress {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.day-card__macros {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 8px;
}

.day-card__extra {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  font-size: 12px;
}

.day-card__counts {
  font-size: 12px;
}
</style>
