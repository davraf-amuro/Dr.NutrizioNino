<template>
  <n-space vertical size="medium">
    <n-text v-if="day.unresolvedCount > 0" depth="3">
      {{ day.unresolvedCount }}
      {{ day.unresolvedCount === 1 ? 'voce provvisoria' : 'voci provvisorie' }}: i totali sono
      sottostimati.
    </n-text>

    <EmptyState v-if="!day.sections.length" title="Nessuna voce registrata per questo giorno." />

    <template v-else>
      <div v-if="energyId" class="detail__split">
        <n-text strong>Ripartizione delle kcal tra i pasti</n-text>
        <div
          class="detail__bar"
          role="img"
          :aria-label="`Ripartizione kcal: ${splitSummary}`"
        >
          <div
            v-for="(part, index) in kcalSplit"
            :key="part.key"
            class="detail__bar-part"
            :style="{ width: `${part.percent}%`, backgroundColor: seriesColor(index) }"
            :title="`${part.name}: ${formatNumber(part.kcal)} kcal (${Math.round(part.percent)}%)`"
          />
        </div>
        <ul class="detail__legend">
          <li v-for="(part, index) in kcalSplit" :key="part.key">
            <span class="detail__swatch" :style="{ backgroundColor: seriesColor(index) }" />
            {{ part.name }}: {{ formatNumber(part.kcal) }} kcal ({{ Math.round(part.percent) }}%)
          </li>
        </ul>
      </div>

      <div class="detail__table-wrap">
        <n-table size="small" :single-line="false" striped>
          <thead>
            <tr>
              <th>Nutriente</th>
              <th v-for="s in day.sections" :key="s.sectionId ?? 'none'" class="detail__num">
                {{ s.sectionName }}
              </th>
              <th class="detail__num">Totale</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="n in nutrients" :key="n.nutrientId">
              <td>{{ n.name }} ({{ n.unit }})</td>
              <td v-for="s in day.sections" :key="s.sectionId ?? 'none'" class="detail__num">
                {{ formatNumber(sectionTotal(s, n.nutrientId)) }}
              </td>
              <td class="detail__num">
                <n-text strong>{{ formatNumber(dayTotal(day, n.nutrientId)) }}</n-text>
              </td>
            </tr>
          </tbody>
        </n-table>
      </div>
    </template>
  </n-space>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NSpace, NTable, NText } from 'naive-ui'
import EmptyState from '@/components/shared/EmptyState.vue'
import { seriesColor } from '@/core/theme/chartTheme'
import type {
  DiaryAnalysisDayDto,
  DiaryAnalysisNutrientDto
} from '@/Interfaces/diary/DiaryAnalysisDto'
import {
  NUTRIENT_NAMES,
  dayTotal,
  formatNumber,
  nutrientIdByName,
  sectionTotal
} from '@/modules/diary/diaryAnalysis'

const props = defineProps<{ day: DiaryAnalysisDayDto; nutrients: DiaryAnalysisNutrientDto[] }>()

const energyId = computed(() => nutrientIdByName(props.nutrients, NUTRIENT_NAMES.energy))

const kcalSplit = computed(() => {
  const id = energyId.value
  if (!id) return []
  const parts = props.day.sections.map((s) => ({
    key: s.sectionId ?? 'none',
    name: s.sectionName,
    kcal: sectionTotal(s, id)
  }))
  const sum = parts.reduce((a, p) => a + p.kcal, 0)
  return parts.map((p) => ({ ...p, percent: sum > 0 ? (p.kcal / sum) * 100 : 0 }))
})

const splitSummary = computed(() =>
  kcalSplit.value.map((p) => `${p.name} ${Math.round(p.percent)}%`).join(', ')
)
</script>

<style scoped>
.detail__bar {
  display: flex;
  height: 16px;
  gap: 2px;
  border-radius: 999px;
  overflow: hidden;
  margin: 6px 0;
}

.detail__bar-part {
  height: 100%;
}

.detail__legend {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 16px;
  list-style: none;
  padding: 0;
  margin: 0;
  font-size: 13px;
}

.detail__swatch {
  display: inline-block;
  width: 10px;
  height: 10px;
  border-radius: 2px;
  margin-right: 4px;
}

.detail__table-wrap {
  overflow-x: auto;
}

.detail__num {
  text-align: right;
  white-space: nowrap;
}
</style>
