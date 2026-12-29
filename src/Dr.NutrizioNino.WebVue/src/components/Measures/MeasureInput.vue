<template>
  <div class="measure-input">
    <div class="measure-input__fields">
      <n-form-item :label="quantityLabel" class="measure-input__cell">
        <n-input-number
          v-model:value="quantity"
          :min="measureId ? MEASURE_QUANTITY_MIN : DIARY_GRAMS_MIN"
          :max="measureId ? MEASURE_QUANTITY_MAX : MEASURE_GRAMS_MAX"
          :step="measureId ? MEASURE_QUANTITY_STEP : MEASURE_GRAMS_STEP"
          :show-button="false"
          :input-props="{ 'aria-label': quantityLabel }"
        />
      </n-form-item>
      <n-form-item label="Misura" class="measure-input__cell">
        <n-select
          v-if="measures.length"
          v-model:value="selectedMeasure"
          :options="measureOptions"
          aria-label="Misura"
        />
        <n-text v-else>g</n-text>
      </n-form-item>
    </div>
    <n-text depth="3" aria-live="polite" class="measure-input__result">
      {{ resolvedGrams === null ? '' : `= ${formatGrams(resolvedGrams)}` }}
    </n-text>
  </div>
</template>

<script setup lang="ts">
import { computed, watch } from 'vue'
import { NFormItem, NInputNumber, NSelect, NText } from 'naive-ui'
import { formatGrams } from '@/core/utils/formatMeasure'
import {
  DIARY_GRAMS_MIN,
  MEASURE_GRAMS_MAX,
  MEASURE_GRAMS_STEP,
  MEASURE_QUANTITY_MAX,
  MEASURE_QUANTITY_MIN,
  MEASURE_QUANTITY_STEP
} from '@/modules/measures/measureLimits'
import type { PortionMeasureDto } from '@/Interfaces/measures/PortionMeasureDto'

const gramsValue = 'grams'

const props = defineProps<{
  measures: PortionMeasureDto[]
}>()

const quantity = defineModel<number | null>('quantity', { required: true })
/** Id della misura scelta; null = grammi */
const measureId = defineModel<string | null>('measureId', { required: true })

const selectedMeasure = computed({
  get: () => measureId.value ?? gramsValue,
  set: (value: string) => {
    measureId.value = value === gramsValue ? null : value
  }
})

const measureOptions = computed(() => [
  { label: 'g', value: gramsValue },
  ...props.measures.map((m) => ({ label: m.name, value: m.id }))
])

const quantityLabel = computed(() => (measureId.value ? 'Quantità' : 'Grammi'))

// Solo a video: il server ricalcola i grammi in modo autoritativo
const resolvedGrams = computed<number | null>(() => {
  if (!measureId.value || quantity.value === null) return null
  const measure = props.measures.find((m) => m.id === measureId.value)
  if (!measure) return null
  return Math.round(quantity.value * measure.grams * 10) / 10
})

// Misura non più tra quelle disponibili (cambio di alimento): torna ai grammi
watch(
  () => props.measures,
  (list) => {
    if (measureId.value && !list.some((m) => m.id === measureId.value)) measureId.value = null
  }
)
</script>

<style scoped>
.measure-input__fields {
  display: flex;
  flex-wrap: wrap;
  gap: 0 16px;
}

.measure-input__cell {
  flex: 1 1 160px;
}

.measure-input__result {
  display: block;
  min-height: 1.5em;
  margin-top: -8px;
  margin-bottom: 12px;
}
</style>
