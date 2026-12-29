<template>
  <div class="list">
    <n-input
      v-model:value="searchQuery"
      placeholder="Cerca per nome..."
      clearable
      class="list__search"
      :input-props="{ 'aria-label': 'Cerca per nome' }"
    />
    <ResponsiveTable
      :columns="columns"
      :data="filteredData"
      :row-key="(row: Nutrient) => row.id"
      :scroll-x="640"
      label="Lista nutrienti"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, h } from 'vue'
import type { Nutrient } from '@/Interfaces/Nutrients/Nutrient'
import type { UnitOfMeasureDto } from '@/Interfaces/UnitOfMeasureDto'
import { NButton, NInput, NSpace, type DataTableColumns } from 'naive-ui'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import { useTableSearch } from '@/core/composables/useTableSearch'

const props = defineProps<{
  nutrients: Nutrient[]
  unitsOfMeasures: UnitOfMeasureDto[]
}>()

const emit = defineEmits<{
  edit: [nutrient: Nutrient]
  delete: [nutrient: Nutrient]
  reorder: []
}>()

const { searchQuery, filteredData } = useTableSearch(() => props.nutrients, 'name')

const uomMap = computed(() => {
  const map = new Map<string, string>()
  for (const u of props.unitsOfMeasures) map.set(u.id, u.abbreviation)
  return map
})

const columns: DataTableColumns<Nutrient> = [
  { title: 'Ordine', key: 'positionOrder', width: 90, defaultSortOrder: 'ascend', sorter: (a, b) => a.positionOrder - b.positionOrder },
  { title: 'Nome', key: 'name', sorter: 'default' },
  {
    title: 'Unità di misura default',
    key: 'defaultUnitOfMeasureId',
    width: 180,
    render: (row) => uomMap.value.get(row.defaultUnitOfMeasureId) ?? '—'
  },
  {
    title: 'Azioni',
    key: 'actions',
    width: 180,
    render: (row) =>
      h(NSpace, { size: 'small' }, () => [
        h(NButton, { size: 'small', type: 'primary', secondary: true, onClick: () => emit('edit', row) }, { default: () => 'Modifica' }),
        h(NButton, { size: 'small', type: 'error', tertiary: true, onClick: () => emit('delete', row) }, { default: () => 'Elimina' })
      ])
  }
]
</script>

<style scoped>
.list {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.list__search {
  max-width: 420px;
}
</style>
