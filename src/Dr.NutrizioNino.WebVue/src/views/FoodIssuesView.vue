<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { NRadioButton, NRadioGroup, NTag, useDialog, useMessage } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import FoodIssuesTable from '@/components/FoodIssues/FoodIssuesTable.vue'
import { useFoodIssues } from '@/modules/foodIssues/composables/useFoodIssues'
import type { FoodIssueDto, FoodIssueFilter, FoodIssueStatus } from '@/Interfaces/foodIssues/FoodIssueDto'

const route = useRoute()
const router = useRouter()
const dialog = useDialog()
const message = useMessage()
const { issues, isLoading, errorMessage, loadIssues, resolve } = useFoodIssues()

const status = ref<FoodIssueStatus>('open')

const queryString = (value: unknown): string | null =>
  typeof value === 'string' && value.length > 0 ? value : null

const batchId = computed(() => queryString(route.query.lotto))
const foodId = computed(() => queryString(route.query.foodId))

const filter = computed<FoodIssueFilter>(() => ({
  status: status.value,
  batchId: batchId.value,
  foodId: foodId.value
}))

const emptyText = computed(() => {
  if (status.value === 'open') return 'Nessun problema aperto: tutto in ordine.'
  if (status.value === 'resolved') return 'Nessun problema risolto.'
  return 'Nessun problema registrato.'
})

const removeQueryFilter = (key: 'lotto' | 'foodId') => {
  const { [key]: _removed, ...rest } = route.query
  void _removed
  router.replace({ path: route.path, query: rest })
}

const handleResolve = (issue: FoodIssueDto) => {
  dialog.warning({
    title: 'Segna come risolto',
    content: `Il problema "${issue.message}" su "${issue.foodName}" sarà segnato come risolto. Continuare?`,
    positiveText: 'Risolto',
    negativeText: 'Annulla',
    onPositiveClick: async () => {
      const done = await resolve(issue, filter.value)
      if (done) message.success('Problema segnato come risolto.')
    }
  })
}

watch(filter, () => loadIssues(filter.value))
onMounted(() => loadIssues(filter.value))
</script>

<template>
  <div class="page">
    <PageHeader
      title="Problemi sugli alimenti"
      subtitle="Valori dubbi o mancanti da controllare e segnare come risolti."
    />

    <ErrorState v-if="errorMessage" :message="errorMessage" />

    <div class="toolbar issues-filters">
      <n-radio-group v-model:value="status" name="issue-status" aria-label="Stato dei problemi">
        <n-radio-button value="open">Aperti</n-radio-button>
        <n-radio-button value="resolved">Risolti</n-radio-button>
        <n-radio-button value="all">Tutti</n-radio-button>
      </n-radio-group>

      <n-tag v-if="batchId" closable type="info" @close="removeQueryFilter('lotto')">
        Lotto {{ batchId.slice(0, 8) }} — rimuovi filtro
      </n-tag>
      <n-tag v-if="foodId" closable type="info" @close="removeQueryFilter('foodId')">
        Un solo alimento — rimuovi filtro
      </n-tag>
    </div>

    <FoodIssuesTable
      :issues="issues"
      :empty-text="emptyText"
      :loading="isLoading"
      @resolve="handleResolve"
    />
  </div>
</template>

<style scoped>
.issues-filters :deep(.n-radio-button) {
  display: inline-flex;
  align-items: center;
  min-height: var(--hit-target-min);
}
</style>
