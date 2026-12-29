<template>
  <div v-if="percent === null" class="macro-progress" :class="{ 'macro-progress--compact': compact }">
    <n-text class="macro-progress__text">{{ label }} {{ shown(value) }} {{ unit }}</n-text>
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
    <div class="macro-progress__text">
      <n-text>{{ mainText }}</n-text>
      <n-text v-if="isOver" depth="3"> · oltre l'obiettivo</n-text>
    </div>

    <div class="macro-progress__bar">
      <n-progress
        type="line"
        :percentage="Math.min(percent, PROGRESS_MAX_PERCENT)"
        :show-indicator="false"
        :height="height"
        :color="themeVars.primaryColor"
      />
      <!-- Fascia obiettivo ±10%: dal 90% al 100% della barra (oltre è tagliata) -->
      <span
        class="macro-progress__band"
        :title="`Fascia obiettivo ±${bandPercent}%`"
        aria-hidden="true"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NProgress, NText, useThemeVars } from 'naive-ui'
import {
  BAND_START_PERCENT,
  BAND_VISIBLE_WIDTH_PERCENT,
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
}>()

const themeVars = useThemeVars()

const percent = computed(() => percentOfTarget(props.value, props.target))
const isOver = computed(() => percent.value !== null && percent.value > PROGRESS_MAX_PERCENT)
const height = computed(() => (props.compact ? PROGRESS_HEIGHT_PX.compact : PROGRESS_HEIGHT_PX.regular))
const bandPercent = TARGET_BAND * PROGRESS_MAX_PERCENT
const bandLeft = `${BAND_START_PERCENT}%`
const bandWidth = `${BAND_VISIBLE_WIDTH_PERCENT}%`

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

.macro-progress__bar {
  position: relative;
}

.macro-progress__band {
  position: absolute;
  top: 0;
  bottom: 0;
  left: v-bind('bandLeft');
  width: v-bind('bandWidth');
  border-left: 2px solid v-bind('themeVars.textColor3');
  background: v-bind('themeVars.textColor3');
  opacity: 0.3;
  pointer-events: auto;
}
</style>
