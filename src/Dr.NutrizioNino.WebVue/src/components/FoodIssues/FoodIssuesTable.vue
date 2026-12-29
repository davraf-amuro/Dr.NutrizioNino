<template>
  <ResponsiveTable
    :columns="columns"
    :data="issues"
    :row-key="(row: FoodIssueDto) => row.id"
    :pagination="{ pageSize: 25 }"
    :scroll-x="1100"
    :loading="loading"
    title-key="foodName"
    label="Elenco problemi sugli alimenti"
  >
    <template #empty>
      <EmptyState :title="emptyText" icon="issues" />
    </template>
  </ResponsiveTable>
</template>

<script setup lang="ts">
import { h } from 'vue'
import { RouterLink } from 'vue-router'
import { NButton, NTag, type DataTableColumns } from 'naive-ui'
import EmptyState from '@/components/shared/EmptyState.vue'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import type { FoodIssueDto } from '@/Interfaces/foodIssues/FoodIssueDto'

defineProps<{
  issues: FoodIssueDto[]
  emptyText: string
  loading?: boolean
}>()

const emit = defineEmits<{
  resolve: [issue: FoodIssueDto]
}>()

const severityLabels: Record<string, { label: string; type: 'error' | 'warning' | 'info' }> = {
  error: { label: 'Errore', type: 'error' },
  warning: { label: 'Avviso', type: 'warning' },
  info: { label: 'Info', type: 'info' }
}

const sourceLabels: Record<string, string> = {
  mcp: 'Salvataggio',
  skill: 'Skill foto',
  web: 'Web',
  system: 'Sistema'
}

const formatDateTime = (iso: string): string =>
  new Date(iso).toLocaleString('it-IT', { dateStyle: 'short', timeStyle: 'short' })

const shortBatch = (batchId: string): string => batchId.slice(0, 8)

const columns: DataTableColumns<FoodIssueDto> = [
  {
    title: 'Alimento',
    key: 'foodName',
    minWidth: 160,
    sorter: (a, b) => a.foodName.localeCompare(b.foodName),
    render: (row) =>
      h(
        RouterLink,
        { to: { path: '/foods', query: { edit: row.foodId } }, title: 'Apri l\'alimento per modificarlo' },
        { default: () => row.foodName }
      )
  },
  { title: 'Codice', key: 'code', width: 170 },
  {
    title: 'Nutriente',
    key: 'nutrientName',
    width: 120,
    render: (row) => row.nutrientName ?? '—'
  },
  { title: 'Messaggio', key: 'message', minWidth: 240 },
  {
    title: 'Gravità',
    key: 'severity',
    width: 100,
    render: (row) => {
      const known = severityLabels[row.severity.toLowerCase()]
      return h(
        NTag,
        { size: 'small', type: known?.type ?? 'default', round: true },
        { default: () => known?.label ?? row.severity }
      )
    }
  },
  {
    title: 'Origine',
    key: 'source',
    width: 110,
    render: (row) => sourceLabels[row.source] ?? row.source
  },
  {
    title: 'Lotto',
    key: 'batchId',
    width: 100,
    render: (row) =>
      row.batchId
        ? h(
            RouterLink,
            { to: { path: '/food-issues', query: { lotto: row.batchId } }, title: row.batchId },
            { default: () => shortBatch(row.batchId as string) }
          )
        : '—'
  },
  {
    title: 'Data',
    key: 'createdAt',
    width: 140,
    sorter: (a, b) => a.createdAt.localeCompare(b.createdAt),
    render: (row) => formatDateTime(row.createdAt)
  },
  {
    title: 'Azioni',
    key: 'actions',
    fixed: 'right',
    width: 120,
    render: (row) =>
      row.resolvedAt
        ? h(
            NTag,
            { size: 'small', type: 'success' },
            { default: () => `Risolto${row.resolvedBy ? ` da ${row.resolvedBy}` : ''}` }
          )
        : h(
            NButton,
            { size: 'small', type: 'primary', onClick: () => emit('resolve', row) },
            { default: () => 'Risolto' }
          )
  }
]
</script>
