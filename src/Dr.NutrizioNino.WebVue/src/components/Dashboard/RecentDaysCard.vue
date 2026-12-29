<template>
  <n-card size="medium">
    <SectionHeader title="Ultime giornate">
      <template #actions><RouterLink to="/diary">Tutto il diario</RouterLink></template>
    </SectionHeader>
    <ul class="recent">
      <li v-for="d in days" :key="d.day">
        <RouterLink :to="{ path: '/diary', query: { day: d.day } }" class="recent__link">
          <span class="recent__day">{{ longDayLabel(d.day) }}</span>
          <span class="recent__kcal num">{{ Math.round(d.kcal) }} {{ KCAL_UNIT }}</span>
          <span class="recent__meta">
            {{ d.entryCount }} {{ d.entryCount === 1 ? 'voce' : 'voci' }}
            <n-tag v-if="d.unresolvedCount > 0" size="small" round>provvisorie</n-tag>
            <n-tag v-if="d.incomplete" size="small" type="warning" round>forse incompleta</n-tag>
          </span>
        </RouterLink>
      </li>
    </ul>
  </n-card>
</template>

<script setup lang="ts">
import { RouterLink } from 'vue-router'
import { NCard, NTag } from 'naive-ui'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import type { RecentDay } from '@/modules/dashboard/composables/useDashboard'
import { KCAL_UNIT, longDayLabel } from '@/modules/diary/diaryAnalysis'

defineProps<{ days: RecentDay[] }>()
</script>

<style scoped>
.recent {
  margin-top: var(--nutri-space-2);
  padding: 0;
  list-style: none;
}

.recent li + li {
  border-top: 1px solid var(--c-panel-line);
}

.recent__link {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 2px var(--nutri-space-3);
  padding: var(--nutri-space-3) var(--nutri-space-2);
  border-radius: var(--nutri-radius-control);
  color: var(--c-ink);
  text-decoration: none;
  transition: background var(--nutri-transition);
}

.recent__link:hover {
  background: var(--c-nutri-hover);
}

.recent__day {
  font-weight: 600;
}

.recent__day::first-letter {
  text-transform: uppercase;
}

.recent__meta {
  display: flex;
  flex-wrap: wrap;
  grid-column: 1 / -1;
  gap: var(--nutri-space-2);
  color: var(--c-ink-muted);
  font-size: 13px;
}
</style>
