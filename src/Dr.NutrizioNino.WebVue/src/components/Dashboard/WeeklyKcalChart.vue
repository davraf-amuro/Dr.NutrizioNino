<template>
  <n-card size="medium">
    <SectionHeader title="Calorie degli ultimi 7 giorni" :subtitle="subtitle" />
    <div class="weekly-chart" role="img" :aria-label="ariaLabel">
      <Bar :data="chartData" :options="chartOptions" />
    </div>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NCard } from 'naive-ui'
import { BarElement, CategoryScale, Chart as ChartJS, Legend, LinearScale, Tooltip } from 'chart.js'
import annotationPlugin from 'chartjs-plugin-annotation'
import { Bar } from 'vue-chartjs'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import { chartAxisColors } from '@/core/theme/chartTheme'
import { macroColor } from '@/core/theme/macros'
import type { WeekDay } from '@/modules/dashboard/composables/useDashboard'
import { KCAL_UNIT, shortDayLabel } from '@/modules/diary/diaryAnalysis'

ChartJS.register(CategoryScale, LinearScale, BarElement, Tooltip, Legend, annotationPlugin)

const BAR_RADIUS = 6
const BAR_MAX_WIDTH = 48
const TARGET_DASH = [6, 4]
const HEADROOM = 1.1

const props = defineProps<{ days: WeekDay[]; kcalTarget: number | null }>()

const subtitle = computed(() =>
  props.kcalTarget
    ? `Valori in ${KCAL_UNIT}; linea tratteggiata: obiettivo ${Math.round(props.kcalTarget)} ${KCAL_UNIT}`
    : `Valori in ${KCAL_UNIT}`
)

const ariaLabel = computed(
  () =>
    `Calorie per giorno: ${props.days
      .map((d) => `${shortDayLabel(d.day)} ${d.kcal === null ? 'nessuna voce' : `${Math.round(d.kcal)} ${KCAL_UNIT}`}`)
      .join(', ')}`
)

const chartData = computed(() => ({
  labels: props.days.map((d) => shortDayLabel(d.day)),
  datasets: [
    {
      label: `Energia (${KCAL_UNIT})`,
      data: props.days.map((d) => (d.kcal === null ? null : Math.round(d.kcal))),
      backgroundColor: macroColor('energy'),
      borderRadius: BAR_RADIUS,
      maxBarThickness: BAR_MAX_WIDTH
    }
  ]
}))

const chartOptions = computed(() => {
  const { text, grid, target } = chartAxisColors.value
  const annotations: Record<string, object> = {}
  if (props.kcalTarget) {
    annotations.target = {
      type: 'line',
      yMin: props.kcalTarget,
      yMax: props.kcalTarget,
      borderColor: target,
      borderWidth: 2,
      borderDash: TARGET_DASH
    }
  }
  return {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom' as const, labels: { color: text } },
      annotation: { annotations }
    },
    scales: {
      x: { ticks: { color: text }, grid: { display: false } },
      y: {
        beginAtZero: true,
        // La linea dell'obiettivo resta visibile anche se tutti i giorni sono sotto
        suggestedMax: props.kcalTarget ? props.kcalTarget * HEADROOM : undefined,
        ticks: { color: text },
        grid: { color: grid }
      }
    }
  }
})
</script>

<style scoped>
.weekly-chart {
  position: relative;
  height: 280px;
  margin-top: var(--nutri-space-4);
}
</style>
