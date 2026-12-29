<template>
  <n-card size="large" title="Confronto nutrienti">
    <div v-if="summaries.length" class="comparison__summary">
      <StatCard
        v-for="s in summaries"
        :key="s.recipeId"
        :label="s.name"
        :value="s.energy ?? '—'"
        :unit="s.energy === null ? undefined : KCAL_UNIT"
        :hint="`per ${s.quantityGrams} g`"
      >
        <ul class="comparison__macros">
          <li v-for="m in s.macros" :key="m.name">
            <span class="comparison__dot" :style="{ background: macroCssColor(m.macro) }" />
            {{ m.name }}
            <span class="num">{{ m.value === null ? '—' : `${m.value} ${GRAM_UNIT}` }}</span>
          </li>
        </ul>
      </StatCard>
    </div>

    <n-data-table
      v-if="rows.length > 0"
      :columns="tableColumns"
      :data="rows"
      :row-key="(row: ComparisonRow) => row.nutrientId"
      :aria-label="ariaLabel"
      size="small"
      :single-line="false"
      :pagination="false"
      :scroll-x="nutrientColumnWidth + columns.length * recipeColumnWidth"
    />
    <EmptyState v-else icon="compare" title="Scegli almeno due ricette e avvia il confronto." />
  </n-card>
</template>

<script setup lang="ts">
import { computed, h } from 'vue'
import { NCard, NDataTable, NText, type DataTableColumns } from 'naive-ui'
import EmptyState from '@/components/shared/EmptyState.vue'
import StatCard from '@/components/shared/StatCard.vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
import { GRAM_UNIT, KCAL_UNIT, NUTRIENT_NAMES } from '@/modules/diary/diaryAnalysis'
import type { ComparisonColumn, ComparisonRow } from '@/modules/recipes/composables/useRecipeComparison'

const props = defineProps<{
  columns: ComparisonColumn[]
  rows: ComparisonRow[]
}>()

const nutrientColumnWidth = 180
const recipeColumnWidth = 150

const MACROS: { name: string; macro: MacroKey }[] = [
  { name: NUTRIENT_NAMES.carbs, macro: 'carbs' },
  { name: NUTRIENT_NAMES.protein, macro: 'protein' },
  { name: NUTRIENT_NAMES.fat, macro: 'fat' }
]

// Energia e macro in evidenza: gli stessi valori della tabella, senza nuovi calcoli
const valueOf = (nutrientName: string, recipeId: string): number | null =>
  props.rows.find((row) => row.name === nutrientName)?.values[recipeId] ?? null

const summaries = computed(() =>
  props.rows.length
    ? props.columns.map((column) => ({
        ...column,
        energy: valueOf(NUTRIENT_NAMES.energy, column.recipeId),
        macros: MACROS.map((m) => ({ ...m, value: valueOf(m.name, column.recipeId) }))
      }))
    : []
)

const ariaLabel = computed(
  () => `Confronto nutrienti tra ${props.columns.map((column) => column.name).join(', ')}`
)

/** Valore più alto della riga: null quando la riga non ha valori confrontabili o sono tutti pari. */
const rowMax = (row: ComparisonRow): number | null => {
  const values = Object.values(row.values).filter((value): value is number => value !== null)
  if (values.length < 2) return null

  const max = Math.max(...values)
  const isTie = values.every((value) => value === max)
  return isTie ? null : max
}

/** Cella vuota se il nutriente non è presente nella ricetta; il massimo è marcato anche testualmente. */
const renderCell = (row: ComparisonRow, recipeId: string) => {
  const value = row.values[recipeId]
  if (value === null || value === undefined) {
    return h(NText, { depth: 3, ariaLabel: 'Nutriente non presente' }, () => '—')
  }

  const isMax = value === rowMax(row)
  return h(
    NText,
    { type: isMax ? 'success' : undefined, strong: isMax },
    () => (isMax ? `${value} ▲ max` : `${value}`)
  )
}

const tableColumns = computed<DataTableColumns<ComparisonRow>>(() => [
  {
    title: 'Nutriente',
    key: 'name',
    width: nutrientColumnWidth
  },
  ...props.columns.map((column) => ({
    title: `${column.name} (${column.quantityGrams} g)`,
    key: column.recipeId,
    render: (row: ComparisonRow) => renderCell(row, column.recipeId)
  }))
])
</script>

<style scoped>
.comparison__summary {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 220px), 1fr));
  gap: var(--nutri-space-3);
  margin-bottom: var(--nutri-space-4);
}

.comparison__macros {
  display: grid;
  gap: var(--nutri-space-1);
  margin-top: var(--nutri-space-2);
  padding: 0;
  font-size: 14px;
  list-style: none;
}

.comparison__macros li {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-2);
}

.comparison__macros .num {
  margin-left: auto;
  font-weight: 600;
}

.comparison__dot {
  width: 10px;
  height: 10px;
  border-radius: 3px;
}
</style>
