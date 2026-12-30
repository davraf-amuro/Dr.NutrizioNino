<template>
  <n-card title="Andamento del peso" size="large">
    <div class="progress">
      <QuickWeightForm v-if="entries.length" :last-weight="points.at(-1)?.weight ?? null" @saved="emit('saved')" />

      <EmptyState
        v-if="!points.length"
        icon="calendar"
        title="Nessuna pesata registrata"
        description="Salva una misurazione completa nel tab Alimentazione: da lì in poi basta il peso."
      />

      <template v-else>
        <p class="progress__summary num">{{ summary }}</p>
        <p v-if="forecast" class="progress__hint">
          Peso ideale indicativamente {{ forecastText(forecast) }}. È una stima: la tendenza conta più della singola pesata.
        </p>

        <div class="progress__chart" role="img" :aria-label="summary">
          <Line :data="chartData" :options="chartOptions" />
        </div>

        <details>
          <summary>Tutte le pesate</summary>
          <n-table size="small" class="progress__table">
            <thead>
              <tr><th>Data</th><th>Peso</th><th>Media {{ TREND_DAYS }} giorni</th></tr>
            </thead>
            <tbody>
              <tr v-for="p in [...points].reverse()" :key="p.time">
                <td>{{ formatDate(p.time) }}</td>
                <td class="num">{{ formatKg(p.weight) }}</td>
                <td class="num">{{ formatKg(p.trend) }}</td>
              </tr>
            </tbody>
          </n-table>
        </details>
      </template>
    </div>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NCard, NTable } from 'naive-ui'
import { Chart as ChartJS, Filler, Legend, LinearScale, LineElement, PointElement, Tooltip, type ChartOptions } from 'chart.js'
import { Line } from 'vue-chartjs'
import EmptyState from '@/components/shared/EmptyState.vue'
import QuickWeightForm from '@/components/UserProfile/QuickWeightForm.vue'
import { chartAxisColors } from '@/core/theme/chartTheme'
import { themeTokens } from '@/core/theme/themeTokens'
import { parseDayKey } from '@/core/utils/dayKey'
import type { EnergyCardDto } from '@/Interfaces/userProfile/EnergyCardDto'
import type { ProfileEntryDto } from '@/Interfaces/userProfile/ProfileEntryDto'
import { TREND_DAYS, buildWeightPoints, forecastText, formatKg, parseUtc } from '@/modules/userProfile/weightTrend'

ChartJS.register(LinearScale, LineElement, PointElement, Filler, Tooltip, Legend)

const IDEAL_DASH = [6, 4]
const LINE_WIDTH = 2
const POINT_RADIUS = 4
const MAX_TICKS = 6
// Margine sull'asse del tempo: con una sola pesata l'asse si allargherebbe ad anni
const AXIS_PADDING_MS = 3 * 24 * 60 * 60 * 1000
// Trasparenza esadecimale della banda di previsione
const FORECAST_ALPHA = '33'
const FORECAST_LABEL = 'Previsione'

const props = defineProps<{ entries: ProfileEntryDto[]; card: EnergyCardDto | null }>()
const emit = defineEmits<{ saved: [] }>()

const points = computed(() => buildWeightPoints(props.entries))
const forecast = computed(() => props.card?.forecast ?? null)
const idealWeight = computed(() => props.entries[0]?.idealWeightKg ?? null)

const formatDate = (time: number): string => new Date(time).toLocaleDateString('it-IT')
// Senza anno: sul telefono le date intere si sovrappongono
const formatTick = (time: number): string => new Date(time).toLocaleDateString('it-IT', { day: 'numeric', month: 'short' })

const summary = computed(() => {
  const last = points.value.at(-1)
  if (!last) return ''
  const parts = [`Ultima pesata ${formatKg(last.weight)}`, `media ${TREND_DAYS} giorni ${formatKg(last.trend)}`]
  if (idealWeight.value !== null) parts.push(`peso ideale ${formatKg(idealWeight.value)}`)
  return parts.join(' · ')
})

const timeAxis = computed(() => {
  const first = points.value[0]?.time ?? 0
  const last = points.value.at(-1)?.time ?? 0
  const end = forecast.value ? Math.max(last, parseDayKey(forecast.value.latest).getTime()) : last
  return { min: first - AXIS_PADDING_MS, max: end + AXIS_PADDING_MS }
})

const chartData = computed(() => {
  const t = themeTokens.value
  const datasets = [
    {
      label: `Media ${TREND_DAYS} giorni`,
      data: points.value.map((p) => ({ x: p.time, y: p.trend })),
      borderColor: t.energy,
      backgroundColor: t.energy,
      borderWidth: LINE_WIDTH,
      pointRadius: 0,
      showLine: true
    },
    {
      label: 'Pesate',
      data: points.value.map((p) => ({ x: p.time, y: p.weight })),
      borderColor: t.inkMuted,
      backgroundColor: t.inkMuted,
      pointRadius: POINT_RADIUS,
      showLine: false
    }
  ]

  const card = props.card
  const f = forecast.value
  const earliest = f && parseDayKey(f.earliest).getTime()
  const latest = f && parseDayKey(f.latest).getTime()

  const ideal = idealWeight.value === null ? [] : [{
    label: 'Peso ideale',
    data: [{ x: timeAxis.value.min, y: idealWeight.value }, { x: timeAxis.value.max, y: idealWeight.value }],
    borderColor: t.ink,
    backgroundColor: t.ink,
    borderDash: IDEAL_DASH,
    borderWidth: LINE_WIDTH,
    pointRadius: 0,
    showLine: true
  }]

  // Triangolo dalla scheda ai due estremi: più lontana la data, più larga l'incertezza
  const origin = card && { x: parseUtc(card.computedAt).getTime(), y: card.weightKg }
  const band = origin && earliest && latest ? [{
    label: FORECAST_LABEL,
    data: [origin, { x: earliest, y: card.idealWeightKg }, { x: latest, y: card.idealWeightKg }, origin],
    borderColor: 'transparent',
    backgroundColor: `${t.energy}${FORECAST_ALPHA}`,
    fill: 'shape',
    pointRadius: 0,
    showLine: true
  }] : []

  return { datasets: [...datasets, ...ideal, ...band] }
})

const chartOptions = computed<ChartOptions<'line'>>(() => {
  const { text, grid } = chartAxisColors.value
  return {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom', labels: { color: text } },
      tooltip: {
        callbacks: {
          title: (items) => (items.length ? formatDate(items[0].parsed.x ?? 0) : ''),
          label: (item) => `${item.dataset.label}: ${formatKg(item.parsed.y ?? 0)}`
        }
      }
    },
    scales: {
      x: {
        type: 'linear',
        ...timeAxis.value,
        ticks: { color: text, maxTicksLimit: MAX_TICKS, callback: (value) => formatTick(Number(value)) },
        grid: { display: false }
      },
      y: { title: { display: true, text: 'kg', color: text }, ticks: { color: text }, grid: { color: grid } }
    }
  }
})
</script>

<style scoped>
.progress {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.progress__summary {
  font-weight: 600;
}

.progress__hint {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.progress__chart {
  position: relative;
  height: 340px;
}

.progress__table {
  margin-top: var(--nutri-space-2);
}
</style>
