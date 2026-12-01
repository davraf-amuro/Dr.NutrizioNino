<template>
  <n-card title="Totali del giorno" size="small">
    <n-text v-if="!hasTarget" depth="3" class="totals__hint">
      Fabbisogno non impostato: sono mostrati solo i valori. Puoi impostarlo dal profilo.
    </n-text>
    <div class="totals__grid">
      <div v-for="row in rows" :key="row.key" class="totals__item">
        <div class="totals__head">
          <n-text strong>{{ row.label }}</n-text>
          <n-text>
            {{ format(row.total) }} {{ row.unit }}
            <template v-if="row.target !== null"> / {{ format(row.target) }} {{ row.unit }}</template>
          </n-text>
        </div>
        <template v-if="row.percent !== null">
          <n-progress
            type="line"
            :percentage="Math.min(row.percent, 100)"
            :show-indicator="false"
            :height="10"
            :status="row.percent > 110 ? 'warning' : 'default'"
            :aria-label="`${row.label}: ${row.percent}% del fabbisogno`"
          />
          <n-text depth="3" class="totals__percent">{{ row.percent }}% del fabbisogno</n-text>
        </template>
      </div>
    </div>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NCard, NProgress, NText } from 'naive-ui'
import type { DiaryTotalRow } from '@/modules/diary/diaryTotals'

const props = defineProps<{ rows: DiaryTotalRow[] }>()

const hasTarget = computed(() => props.rows.some((r) => r.target !== null))

const format = (value: number): string => String(Math.round(value * 10) / 10)
</script>

<style scoped>
.totals__grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 16px;
}

.totals__hint {
  display: block;
  margin-bottom: 12px;
}

.totals__head {
  display: flex;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
  margin-bottom: 4px;
}

.totals__percent {
  font-size: 12px;
}
</style>
