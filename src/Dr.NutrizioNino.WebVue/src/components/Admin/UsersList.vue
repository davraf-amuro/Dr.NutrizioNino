<template>
  <div class="list">
    <n-input
      v-model:value="searchQuery"
      placeholder="Cerca per username..."
      clearable
      class="list__search"
      :input-props="{ 'aria-label': 'Cerca per username' }"
    />
    <ResponsiveTable
      :columns="columns"
      :data="filteredData"
      :row-key="(row: AdminUser) => row.id"
      :scroll-x="820"
      title-key="userName"
      label="Lista utenti"
    />
  </div>
</template>

<script setup lang="ts">
import { h } from 'vue'
import type { AdminUser } from '@/modules/admin/api/admin.api'
import { NButton, NInput, NSpace, NTag, type DataTableColumns } from 'naive-ui'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import { useTableSearch } from '@/core/composables/useTableSearch'

const props = defineProps<{
  users: AdminUser[]
}>()

const emit = defineEmits<{
  edit: [user: AdminUser]
  delete: [user: AdminUser]
}>()

const { searchQuery, filteredData } = useTableSearch(() => props.users, 'userName')

const roleType = (role: string) => role === 'Admin' ? 'error' : 'info'

const columns: DataTableColumns<AdminUser> = [
  { title: 'Username', key: 'userName', sorter: 'default' },
  { title: 'Email', key: 'email', sorter: 'default' },
  { title: 'Data di nascita', key: 'dateOfBirth', width: 140 },
  {
    title: 'Ruolo',
    key: 'role',
    width: 100,
    render: (row) => h(NTag, { size: 'small', type: roleType(row.role) }, { default: () => row.role })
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
