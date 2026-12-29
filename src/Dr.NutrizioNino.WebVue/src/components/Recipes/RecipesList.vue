<template>
  <n-space vertical>
    <n-input
      v-model:value="query"
      :placeholder="`Cerca per nome (almeno ${MIN_SEARCH_LENGTH} caratteri)...`"
      clearable
      aria-label="Cerca per nome"
      :loading="isLoading"
    />
    <n-data-table
      :columns="columns"
      :data="recipes"
      :row-key="(row: FoodDashboardDto) => row.id"
      :single-line="false"
      :bordered="true"
      :pagination="false"
      aria-label="Lista ricette"
    >
      <template #empty>
        <n-empty :description="emptyText" />
      </template>
    </n-data-table>
  </n-space>
</template>

<script setup lang="ts">
import { computed, h, onBeforeUnmount, watch } from 'vue'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { NButton, NDataTable, NEmpty, NInput, NSpace, NTag, type DataTableColumns } from 'naive-ui'

/** Caratteri minimi del nome prima di interrogare il backend. */
const MIN_SEARCH_LENGTH = 3
/** Attesa dopo l'ultima battuta prima di cercare, in millisecondi. */
const SEARCH_DEBOUNCE_MS = 500

defineProps<{ recipes: FoodDashboardDto[]; isLoading?: boolean }>()
const emit = defineEmits<{
  delete: [recipe: FoodDashboardDto]
  detail: [recipe: FoodDashboardDto]
  edit: [recipe: FoodDashboardDto]
  clone: [recipe: FoodDashboardDto]
  search: [name: string]
  clear: []
}>()

// Il testo vive nel composable: la lista si smonta durante creazione, modifica e dettaglio
const query = defineModel<string>('query', { required: true })

const trimmedQuery = computed(() => (query.value ?? '').trim())
const isQueryTooShort = computed(() => trimmedQuery.value.length < MIN_SEARCH_LENGTH)

const emptyText = computed(() =>
  isQueryTooShort.value
    ? `Scrivi almeno ${MIN_SEARCH_LENGTH} caratteri del nome per cercare.`
    : 'Nessuna ricetta corrisponde alla ricerca.'
)

let debounceTimer: ReturnType<typeof setTimeout> | null = null

watch(trimmedQuery, (name) => {
  if (debounceTimer) clearTimeout(debounceTimer)
  if (name.length < MIN_SEARCH_LENGTH) {
    emit('clear')
    return
  }
  debounceTimer = setTimeout(() => emit('search', name), SEARCH_DEBOUNCE_MS)
})

onBeforeUnmount(() => {
  if (debounceTimer) clearTimeout(debounceTimer)
})

const columns: DataTableColumns<FoodDashboardDto> = [
  {
    title: 'Prop.',
    key: 'isOwner',
    width: 60,
    render: (row) => row.isOwner
      ? h(NTag, { size: 'small', type: 'success', round: true }, { default: () => '★' })
      : h('span', { style: 'color:#ccc' }, '—')
  },
  { title: 'Nome', key: 'name', sorter: 'default' },
  { title: 'Kcal', key: 'calorie', width: 90, sorter: (a, b) => (a.calorie ?? 0) - (b.calorie ?? 0) },
  { title: 'Qta', key: 'quantity', width: 90, render: (row) => `${row.quantity} ${row.abbreviation ?? 'g'}` },
  {
    title: 'Azioni',
    key: 'actions',
    width: 320,
    render: (row) =>
      h(NSpace, { size: 'small' }, {
        default: () => [
          h(NButton, { size: 'small', secondary: true, onClick: () => emit('detail', row) }, { default: () => 'Dettaglio' }),
          row.isOwner
            ? h(NButton, { size: 'small', type: 'primary', secondary: true, onClick: () => emit('edit', row) }, { default: () => 'Modifica' })
            : null,
          h(NButton, { size: 'small', onClick: () => emit('clone', row) }, { default: () => 'Clona' }),
          h(NButton, { size: 'small', type: 'error', tertiary: true, onClick: () => emit('delete', row) }, { default: () => 'Elimina' })
        ]
      })
  }
]
</script>
