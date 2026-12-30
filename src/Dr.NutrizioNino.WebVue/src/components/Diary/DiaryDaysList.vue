<template>
  <section class="days">
    <SectionHeader title="Giornate registrate" :subtitle="countText">
      <template #actions>
        <n-select
          v-model:value="sort"
          :options="SORT_OPTIONS"
          class="days__sort"
          aria-label="Ordina le giornate"
        />
      </template>
    </SectionHeader>

    <ul class="days__list" aria-label="Lista giornate del diario">
      <li v-for="row in sortedRows" :key="row.day" class="days__item">
        <div class="days__date">
          <h3 class="days__title">{{ longDayLabel(row.day) }}</h3>
          <div class="days__meta">
            <span>{{ row.entryCount }} {{ row.entryCount === 1 ? 'voce' : 'voci' }}</span>
            <n-tag v-if="row.unresolvedCount > 0" size="small" round>provvisorie</n-tag>
          </div>
        </div>

        <MacroProgress
          label="Kcal"
          :value="row.kcal"
          :target="row.target?.kcal"
          :range="row.target?.ranges.kcal"
          :in-progress="row.day >= today"
          :unit="KCAL_UNIT"
          macro="energy"
        />

        <div class="days__macros">
          <MacroProgress
            v-for="m in DAY_MACROS"
            :key="m.key"
            :label="m.label"
            :value="row[m.key]"
            :target="row.target?.[m.key]"
            :range="row.target?.ranges[m.key]"
            :in-progress="row.day >= today"
            :unit="m.unit"
            :macro="m.macro"
            compact
          />
        </div>

        <n-button
          secondary
          class="days__open"
          :aria-label="`Apri il diario del ${longDayLabel(row.day)}`"
          @click="emit('open', row.day)"
        >
          Apri
        </n-button>
      </li>
    </ul>
  </section>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { NButton, NSelect, NTag } from 'naive-ui'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import { todayKey } from '@/core/utils/dayKey'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import { DAY_MACROS } from '@/components/Diary/dayMacros'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import { KCAL_UNIT, longDayLabel } from '@/modules/diary/diaryAnalysis'

const props = defineProps<{ days: DiaryDaySummaryDto[] }>()
const emit = defineEmits<{ open: [day: string] }>()

const today = todayKey()

type SortKey = 'day-desc' | 'day-asc' | 'kcal-desc' | 'kcal-asc'

const SORT_OPTIONS: { label: string; value: SortKey }[] = [
  { label: 'Dalla più recente', value: 'day-desc' },
  { label: 'Dalla meno recente', value: 'day-asc' },
  { label: 'Kcal decrescenti', value: 'kcal-desc' },
  { label: 'Kcal crescenti', value: 'kcal-asc' }
]

const COMPARATORS: Record<SortKey, (a: DiaryDaySummaryDto, b: DiaryDaySummaryDto) => number> = {
  'day-desc': (a, b) => b.day.localeCompare(a.day),
  'day-asc': (a, b) => a.day.localeCompare(b.day),
  'kcal-desc': (a, b) => b.kcal - a.kcal,
  'kcal-asc': (a, b) => a.kcal - b.kcal
}

const sort = ref<SortKey>('day-desc')
const sortedRows = computed(() => [...props.days].sort(COMPARATORS[sort.value]))

const countText = computed(
  () => `${props.days.length} ${props.days.length === 1 ? 'giornata' : 'giornate'} nell'intervallo`
)
</script>

<style scoped>
.days {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.days__sort {
  width: 210px;
}

.days__list {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-3);
  padding: 0;
  list-style: none;
}

.days__item {
  display: grid;
  grid-template-columns: minmax(170px, 1fr) minmax(200px, 1.2fr) minmax(220px, 1.4fr) auto;
  align-items: center;
  gap: var(--nutri-space-3) var(--nutri-space-4);
  padding: var(--nutri-space-3);
  border: 1px solid var(--c-panel-line);
  border-radius: var(--nutri-radius-card);
  background: var(--c-surface);
  box-shadow: var(--nutri-shadow);
}

.days__title {
  font-size: 16px;
  font-weight: 600;
}

.days__title::first-letter {
  text-transform: uppercase;
}

.days__meta {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-2);
  color: var(--c-ink-muted);
  font-size: 13px;
}

.days__macros {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

@media (max-width: 1023px) {
  .days__item {
    grid-template-columns: minmax(0, 1fr) auto;
  }

  .days__item > .macro-progress,
  .days__macros {
    grid-column: 1 / -1;
  }

  .days__open {
    grid-row: 1;
    grid-column: 2;
    min-height: var(--hit-target-min);
  }
}
</style>
