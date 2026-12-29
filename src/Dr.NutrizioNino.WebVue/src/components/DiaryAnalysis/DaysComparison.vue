<template>
  <n-space vertical size="medium">
    <n-space align="center" size="small">
      <n-switch v-model:value="excludeIncomplete" :aria-label="excludeLabel" />
      <n-text>{{ excludeLabel }}</n-text>
    </n-space>

    <n-text v-if="emptyDays.length" depth="3">
      Giorni senza voci, esclusi dai calcoli: {{ emptyDays.map((d) => shortDayLabel(d.day)).join(', ') }}.
    </n-text>
    <n-text v-if="incompleteDays.length" depth="3">
      Giorni probabilmente incompleti (contrassegnati con *):
      {{ incompleteDays.map((d) => shortDayLabel(d.day)).join(', ') }}.
      {{ excludeIncomplete ? 'Non sono conteggiati nella media.' : 'Sono conteggiati nella media.' }}
    </n-text>
    <n-text v-if="statDays.length < 1" depth="3">
      Nessun giorno utile per media, minimo e massimo.
    </n-text>
    <n-text v-else depth="3">Media, minimo e massimo su {{ statDays.length }} giorni.</n-text>

    <div class="cmp__table-wrap">
      <n-table size="small" :single-line="false" striped>
        <thead>
          <tr>
            <th>Nutriente</th>
            <th v-for="d in days" :key="d.day" class="cmp__num">
              {{ shortDayLabel(d.day) }}<template v-if="d.incomplete"> *</template>
            </th>
            <th class="cmp__num">Media</th>
            <th class="cmp__num">Min</th>
            <th class="cmp__num">Max</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="n in analysis.nutrients" :key="n.nutrientId">
            <td>{{ n.name }} ({{ n.unit }})</td>
            <td v-for="d in days" :key="d.day" class="cmp__num">
              <template v-if="d.empty">-</template>
              <template v-else>
                {{ formatNumber(d.values[n.nutrientId] ?? 0) }}
                <div v-if="cellStatus(n.name, d)" class="cmp__status">
                  {{ shortStatus(cellStatus(n.name, d)!) }}
                </div>
              </template>
            </td>
            <template v-if="statsOf(n.nutrientId)">
              <td class="cmp__num">
                <n-text strong>{{ formatNumber(statsOf(n.nutrientId)!.mean) }}</n-text>
              </td>
              <td class="cmp__num">{{ formatNumber(statsOf(n.nutrientId)!.min) }}</td>
              <td class="cmp__num">{{ formatNumber(statsOf(n.nutrientId)!.max) }}</td>
            </template>
            <template v-else>
              <td class="cmp__num">-</td>
              <td class="cmp__num">-</td>
              <td class="cmp__num">-</td>
            </template>
          </tr>
        </tbody>
      </n-table>
    </div>

    <n-card v-if="tallies.length" size="small" title="Rispetto all'obiettivo impostato">
      <ul class="cmp__tallies">
        <li v-for="t in tallies" :key="t.name">
          <n-text strong>{{ t.name }}</n-text>: {{ t.tally.within }} dentro, {{ t.tally.below }} sotto,
          {{ t.tally.above }} sopra (su {{ t.tally.evaluated }} giorni; fascia di tolleranza
          ±{{ TARGET_BAND * 100 }}%)
        </li>
      </ul>
    </n-card>
    <n-text v-else depth="3">
      Obiettivo non impostato: il confronto con l'obiettivo non è disponibile.
    </n-text>

    <n-card size="small" title="Andamento per giorno">
      <n-space vertical size="small">
        <n-radio-group v-model:value="metric" size="small">
          <n-radio-button value="kcal">Energia (kcal)</n-radio-button>
          <n-radio-button value="macros">Macronutrienti (g)</n-radio-button>
        </n-radio-group>
        <div
          class="cmp__chart"
          role="img"
          :aria-label="chartAriaLabel"
        >
          <Bar :data="chartData" :options="chartOptions" />
        </div>
      </n-space>
    </n-card>
  </n-space>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { NCard, NRadioButton, NRadioGroup, NSpace, NSwitch, NTable, NText } from 'naive-ui'
import {
  BarElement,
  CategoryScale,
  Chart as ChartJS,
  Legend,
  LinearScale,
  Tooltip
} from 'chart.js'
import annotationPlugin from 'chartjs-plugin-annotation'
import { Bar } from 'vue-chartjs'
import { chartAxisColors } from '@/core/theme/chartTheme'
import { macroColor } from '@/core/theme/macros'
import type { DiaryAnalysisDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import {
  NUTRIENT_NAMES,
  TARGET_BAND,
  buildComparisonDays,
  classifyAgainstTarget,
  daysForStats,
  formatNumber,
  nutrientIdByName,
  shortDayLabel,
  statsForNutrient,
  tallyAgainstTarget,
  targetKeyForName,
  type ComparisonDay,
  type TargetStatus
} from '@/modules/diary/diaryAnalysis'

ChartJS.register(CategoryScale, LinearScale, BarElement, Tooltip, Legend, annotationPlugin)

const props = defineProps<{ analysis: DiaryAnalysisDto }>()

const excludeIncomplete = ref(false)
const metric = ref<'kcal' | 'macros'>('kcal')
const excludeLabel = 'Escludi giorni probabilmente incompleti dalla media'

const days = computed(() => buildComparisonDays(props.analysis))
const emptyDays = computed(() => days.value.filter((d) => d.empty))
const incompleteDays = computed(() => days.value.filter((d) => d.incomplete))
const statDays = computed(() => daysForStats(days.value, excludeIncomplete.value))
const chartDays = computed(() => days.value.filter((d) => !d.empty))

const statsOf = (nutrientId: string) => statsForNutrient(statDays.value, nutrientId)

const targetOf = (name: string): number | null => {
  const key = targetKeyForName(name)
  return key ? (props.analysis.target?.[key] ?? null) : null
}

const cellStatus = (name: string, d: ComparisonDay): TargetStatus | null => {
  const id = nutrientIdByName(props.analysis.nutrients, name)
  return id ? classifyAgainstTarget(d.values[id] ?? 0, targetOf(name)) : null
}

const shortStatus = (status: TargetStatus): string =>
  ({ within: 'dentro', below: 'sotto', above: 'sopra' })[status]

const tallies = computed(() =>
  [NUTRIENT_NAMES.energy, NUTRIENT_NAMES.protein, NUTRIENT_NAMES.carbs, NUTRIENT_NAMES.fat].flatMap(
    (name) => {
      const id = nutrientIdByName(props.analysis.nutrients, name)
      if (!id) return []
      const tally = tallyAgainstTarget(chartDays.value, id, targetOf(name))
      return tally ? [{ name, tally }] : []
    }
  )
)

const MACRO_SERIES = [
  { name: NUTRIENT_NAMES.protein, label: 'Proteine (g)', macro: 'protein' },
  { name: NUTRIENT_NAMES.carbs, label: 'Carboidrati (g)', macro: 'carbs' },
  { name: NUTRIENT_NAMES.fat, label: 'Grassi (g)', macro: 'fat' }
] as const

const chartData = computed(() => {
  const labels = chartDays.value.map((d) => shortDayLabel(d.day))
  const series =
    metric.value === 'kcal'
      ? [{ name: NUTRIENT_NAMES.energy, label: 'Energia (kcal)', macro: 'energy' } as const]
      : MACRO_SERIES
  return {
    labels,
    datasets: series.map((s) => {
      const id = nutrientIdByName(props.analysis.nutrients, s.name)
      return {
        label: s.label,
        backgroundColor: macroColor(s.macro),
        borderRadius: 4,
        data: chartDays.value.map((d) => (id ? (d.values[id] ?? 0) : 0))
      }
    })
  }
})

// Linea dell'obiettivo kcal sull'intero grafico (solo nella vista Energia)
const annotations = computed(() => {
  const kcalTarget = props.analysis.target?.kcal
  if (metric.value !== 'kcal' || !kcalTarget) return {}
  return {
    target: {
      type: 'line' as const,
      yMin: kcalTarget,
      yMax: kcalTarget,
      borderColor: chartAxisColors.value.target,
      borderWidth: 2,
      borderDash: [4, 3],
      label: { display: true, content: 'Obiettivo impostato', position: 'end' as const }
    }
  }
})

const chartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: { position: 'bottom' as const, labels: { color: chartAxisColors.value.text } },
    annotation: { annotations: annotations.value }
  },
  scales: {
    x: { ticks: { color: chartAxisColors.value.text }, grid: { display: false } },
    y: {
      beginAtZero: true,
      title: {
        display: true,
        text: metric.value === 'kcal' ? 'kcal' : 'grammi',
        color: chartAxisColors.value.text
      },
      ticks: { color: chartAxisColors.value.text },
      grid: { color: chartAxisColors.value.grid }
    }
  }
}))

const chartAriaLabel = computed(
  () =>
    `Grafico a barre per giorno, ${metric.value === 'kcal' ? 'energia in kcal' : 'proteine, carboidrati e grassi in grammi'}: ` +
    chartDays.value.map((d) => shortDayLabel(d.day)).join(', ')
)
</script>

<style scoped>
.cmp__table-wrap {
  overflow-x: auto;
}

.cmp__num {
  text-align: right;
  white-space: nowrap;
}

.cmp__status {
  color: var(--c-ink-muted);
  font-size: 12px;
}

.cmp__tallies {
  list-style: none;
  padding: 0;
  margin: 0;
  display: grid;
  gap: 4px;
}

.cmp__chart {
  position: relative;
  height: 340px;
}
</style>
