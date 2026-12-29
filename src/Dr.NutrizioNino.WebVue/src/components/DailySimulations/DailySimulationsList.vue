<template>
  <n-space vertical>
    <n-input
      v-model:value="searchQuery"
      placeholder="Cerca per nome..."
      clearable
      :input-props="{ 'aria-label': 'Cerca per nome' }"
    />
    <ResponsiveTable
      :columns="columns"
      :data="filteredData"
      :loading="loading"
      :row-key="(row: DailySimulationListItemDto) => row.id"
      label="Lista simulazioni piano giornaliero"
    >
      <template #empty>
        <EmptyState icon="simulation" title="Nessuna simulazione." />
      </template>
    </ResponsiveTable>
  </n-space>
</template>

<script setup lang="ts">
import { h } from 'vue'
import { NButton, NInput, NSpace, type DataTableColumns } from 'naive-ui'
import EmptyState from '@/components/shared/EmptyState.vue'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import type { DailySimulationListItemDto } from '@/Interfaces/dailySimulations/DailySimulationDto'
import { useTableSearch } from '@/core/composables/useTableSearch'

const props = defineProps<{ simulations: DailySimulationListItemDto[]; loading?: boolean }>()
const emit = defineEmits<{
  detail: [sim: DailySimulationListItemDto]
  clone: [sim: DailySimulationListItemDto]
  delete: [sim: DailySimulationListItemDto]
}>()

const { searchQuery, filteredData } = useTableSearch(() => props.simulations, 'name')

const columns: DataTableColumns<DailySimulationListItemDto> = [
  { title: 'Nome', key: 'name', sorter: 'default' },
  {
    title: 'Voci',
    key: 'entryCount',
    width: 80,
    render: (row) => h('span', row.entryCount)
  },
  {
    title: 'Azioni',
    key: 'actions',
    width: 240,
    render: (row) =>
      h(NSpace, { size: 'small' }, {
        default: () => [
          h(NButton, { size: 'small', secondary: true, onClick: () => emit('detail', row) }, { default: () => 'Apri' }),
          h(NButton, { size: 'small', secondary: true, onClick: () => emit('clone', row) }, { default: () => 'Clona' }),
          h(NButton, { size: 'small', type: 'error', tertiary: true, onClick: () => emit('delete', row) }, { default: () => 'Elimina' })
        ]
      })
  }
]
</script>
