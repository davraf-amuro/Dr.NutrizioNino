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
    :aria-valuenow="Math.min(value, target ?? value)"
    :aria-valuemin="0"
    :aria-valuemax="target ?? 0"
    :aria-label="label"
    :aria-valuetext="fullText"
  >
    <div class="macro-progress__text num">
      <span v-if="macro" class="macro-progress__dot" :style="{ background: barColor }" aria-hidden="true" />
      <n-text>{{ mainText }}</n-text>
      <n-text v-if="isOver" depth="3"> · oltre l'obiettivo</n-text>
    </div>

    <!-- Fascia obiettivo ±10%: dal 90% al 100% della barra (oltre è tagliata) -->
    <ProgressBar
      :percent="percent"
      :color="barColor"
      :height="height"
      :band-start="BAND_START_PERCENT"
      :band-title="`Fascia obiettivo ±${bandPercent}%`"
    />
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NText } from 'naive-ui'
import ProgressBar from '@/components/shared/ProgressBar.vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
import {
  BAND_START_PERCENT,
  KCAL_UNIT,
  PROGRESS_HEIGHT_PX,
  PROGRESS_MAX_PERCENT,
  TARGET_BAND,
  formatNumber,
  percentOfTarget
} from '@/modules/diary/diaryAnalysis'

const props = defineProps<{
  label: string
  value: number
  target: number | null | undefined
  unit: string
  compact?: boolean
  /** Colore della barra; senza, resta quello primario. */
  macro?: MacroKey
}>()

const barColor = computed(() => (props.macro ? macroCssColor(props.macro) : 'var(--c-federal)'))

const percent = computed(() => percentOfTarget(props.value, props.target))
const isOver = computed(() => percent.value !== null && percent.value > PROGRESS_MAX_PERCENT)
const height = computed(() => (props.compact ? PROGRESS_HEIGHT_PX.compact : PROGRESS_HEIGHT_PX.regular))
const bandPercent = TARGET_BAND * PROGRESS_MAX_PERCENT

// kcal intere, grammi a una cifra
const shown = (n: number): string => (props.unit === KCAL_UNIT ? String(Math.round(n)) : formatNumber(n))

const mainText = computed(
  () =>
    `${props.label} ${shown(props.value)} / ${shown(props.target ?? 0)} ${props.unit} · ${percent.value}%`
)
const fullText = computed(() => (isOver.value ? `${mainText.value} · oltre l'obiettivo` : mainText.value))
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
