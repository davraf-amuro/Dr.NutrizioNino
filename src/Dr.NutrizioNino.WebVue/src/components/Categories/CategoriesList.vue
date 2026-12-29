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
      :row-key="(row: Category) => row.id"
      :scroll-x="420"
      label="Lista categorie"
    />
  </div>
</template>

<script setup lang="ts">
import { h } from 'vue'
import type { Category } from '@/Interfaces/Category'
import { NButton, NInput, NSpace, type DataTableColumns } from 'naive-ui'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import { useTableSearch } from '@/core/composables/useTableSearch'

const props = defineProps<{
  categories: Category[]
}>()

const emit = defineEmits<{
  edit: [category: Category]
  delete: [category: Category]
}>()

const { searchQuery, filteredData } = useTableSearch(() => props.categories, 'name')

const columns: DataTableColumns<Category> = [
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
