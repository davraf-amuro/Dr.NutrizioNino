<template>
  <div v-if="percent === null" class="macro-progress" :class="{ 'macro-progress--compact': compact }">
    <div class="macro-progress__text num">
      <span v-if="macro" class="macro-progress__dot" :style="{ background: barColor }" aria-hidden="true" />
      <n-text>{{ label }} {{ shown(value) }} {{ unit }}</n-text>
    </div>
  </div>

  <div
    v-else
    class="macro-progress"
    :class="{ 'macro-progress--compact': compact }"
    role="progressbar"
    :aria-valuenow="Math.min(value, scaleValue)"
    :aria-valuemin="0"
    :aria-valuemax="scaleValue"
    :aria-label="label"
    :aria-valuetext="fullText"
  >
    <div class="macro-progress__text num">
      <span v-if="macro" class="macro-progress__dot" :style="{ background: barColor }" aria-hidden="true" />
      <n-text>{{ mainText }}</n-text>
      <n-text v-if="compact && statusText" depth="3"> · {{ statusText }}</n-text>
    </div>

    <ProgressBar
      :percent="percent"
      :color="barColor"
      :height="height"
      :scale-max="PROGRESS_SCALE_PERCENT"
      :band="band"
    />

    <n-text v-if="!compact && detailText" depth="3" class="macro-progress__range num">{{ detailText }}</n-text>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NText } from 'naive-ui'
import ProgressBar from '@/components/shared/ProgressBar.vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
import type { TargetRangeDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import {
  KCAL_UNIT,
  PROGRESS_HEIGHT_PX,
  PROGRESS_SCALE_PERCENT,
  classifyAgainstRange,
  formatNumber,
  percentOfTarget
} from '@/modules/diary/diaryAnalysis'

const props = defineProps<{
  label: string
  value: number
  target: number | null | undefined
  /** Range corretto calcolato dal server; max null = solo minimo. */
  range?: TargetRangeDto | null
  unit: string
  compact?: boolean
  /** Giornata ancora in corso: essere sotto il range è normale e non si segnala. */
  inProgress?: boolean
  /** Colore della barra; senza, resta quello primario. */
  macro?: MacroKey
}>()

const FULL_PERCENT = 100

const barColor = computed(() => (props.macro ? macroCssColor(props.macro) : 'var(--c-federal)'))

const percent = computed(() => percentOfTarget(props.value, props.target))
const height = computed(() => (props.compact ? PROGRESS_HEIGHT_PX.compact : PROGRESS_HEIGHT_PX.regular))
const scaleValue = computed(() => ((props.target ?? 0) * PROGRESS_SCALE_PERCENT) / FULL_PERCENT)

const band = computed(() => {
  if (!props.range || !props.target) return undefined
  const toPercent = (n: number): number => (n / props.target!) * FULL_PERCENT
  return {
    start: toPercent(props.range.min),
    end: props.range.max === null ? undefined : toPercent(props.range.max)
  }
})

// kcal intere, grammi a una cifra
const shown = (n: number): string => (props.unit === KCAL_UNIT ? String(Math.round(n)) : formatNumber(n))

const mainText = computed(
  () =>
    `${props.label} ${shown(props.value)} / ${shown(props.target ?? 0)} ${props.unit} · ${percent.value}%`
)

const rangeText = computed(() => {
  if (!props.range) return ''
  return props.range.max === null
    ? `minimo ${shown(props.range.min)} ${props.unit}`
    : `range ${shown(props.range.min)}–${shown(props.range.max)} ${props.unit}`
})

const statusText = computed(() => {
  const onlyMinimum = props.range?.max === null
  switch (classifyAgainstRange(props.value, props.range)) {
    case 'above':
      return 'sopra il range'
    case 'below':
      return props.inProgress ? '' : onlyMinimum ? 'sotto il minimo' : 'sotto il range'
    case 'within':
      return onlyMinimum ? 'minimo raggiunto' : 'nel range'
    default:
      return ''
  }
})

const detailText = computed(() => [rangeText.value, statusText.value].filter(Boolean).join(' · '))
const fullText = computed(() => [mainText.value, detailText.value].filter(Boolean).join(' · '))
</script>

<style scoped>
.macro-progress {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.macro-progress--compact {
  gap: 2px;
}

.macro-progress__text {
  font-size: 13px;
}

.macro-progress__range {
  font-size: 12px;
}

.macro-progress--compact .macro-progress__text {
  font-size: 12px;
}

.macro-progress__dot {
  display: inline-block;
  width: 8px;
  height: 8px;
  margin-right: 6px;
  border-radius: 50%;
}
</style>
