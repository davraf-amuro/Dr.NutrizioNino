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
      :row-key="(row: Brand) => row.id"
      :scroll-x="420"
      label="Lista marche"
    />
  </div>
</template>

<script setup lang="ts">
import { h } from 'vue'
import type { Brand } from '@/Interfaces/Brand'
import { NButton, NInput, NSpace, type DataTableColumns } from 'naive-ui'
import OwnerMark from '@/components/shared/OwnerMark.vue'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import { useTableSearch } from '@/core/composables/useTableSearch'

const props = defineProps<{
  brands: Brand[]
}>()

const emit = defineEmits<{
  edit: [brand: Brand]
  delete: [brand: Brand]
}>()

const { searchQuery, filteredData } = useTableSearch(() => props.brands, 'name')

const columns: DataTableColumns<Brand> = [
  {
    title: 'Prop.',
    key: 'isOwner',
    width: 72,
    render: (row) => h(OwnerMark, { isOwner: row.isOwner })
  },
  { title: 'Nome', key: 'name', sorter: 'default' },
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
