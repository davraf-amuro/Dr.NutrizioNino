<template>
  <n-space vertical>
    <n-input
      v-model:value="query"
      :placeholder="`Cerca per nome (almeno ${MIN_SEARCH_LENGTH} caratteri)...`"
      clearable
      aria-label="Cerca per nome"
    />
    <n-data-table
      :columns="columns"
      :data="recipes"
      :row-key="(row: FoodDashboardDto) => row.id"
      :single-line="false"
      :bordered="true"
      remote
      :pagination="pagination"
      :loading="isLoading"
      aria-label="Lista ricette"
      @update:page="(p: number) => emit('update:page', p)"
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
import { DASHBOARD_PAGE_SIZE } from '@/Interfaces/PagedResult'

/** Caratteri minimi del nome prima di interrogare il backend. */
const MIN_SEARCH_LENGTH = 3
/** Attesa dopo l'ultima battuta prima di cercare, in millisecondi. */
const SEARCH_DEBOUNCE_MS = 500

const props = defineProps<{
  recipes: FoodDashboardDto[]
  /** Pagina corrente (da 1) e totale delle ricette filtrate: la paginazione la fa il backend. */
  page: number
  itemCount: number
  isLoading?: boolean
}>()
const emit = defineEmits<{
  delete: [recipe: FoodDashboardDto]
  detail: [recipe: FoodDashboardDto]
  edit: [recipe: FoodDashboardDto]
  clone: [recipe: FoodDashboardDto]
  /** Nome da applicare: '' = tutte le ricette. */
  search: [name: string]
  'update:page': [page: number]
}>()

// Il testo vive nel composable: la lista si smonta durante creazione, modifica e dettaglio
const query = defineModel<string>('query', { required: true })

const trimmedQuery = computed(() => (query.value ?? '').trim())
// Sotto i caratteri minimi il testo non filtra: la griglia mostra tutte le ricette
const effectiveName = computed(() => (trimmedQuery.value.length >= MIN_SEARCH_LENGTH ? trimmedQuery.value : ''))

const pagination = computed(() => ({
  page: props.page,
  pageSize: DASHBOARD_PAGE_SIZE,
  itemCount: props.itemCount,
  prefix: () => `${props.itemCount} ricette`
}))

const emptyText = computed(() =>
  effectiveName.value ? 'Nessuna ricetta corrisponde alla ricerca.' : 'Nessuna ricetta.'
)

let debounceTimer: ReturnType<typeof setTimeout> | null = null

// Il computed cambia solo quando cambia il filtro effettivo: scrivere 1-2 caratteri non rilancia la ricerca
watch(effectiveName, (name) => {
  if (debounceTimer) clearTimeout(debounceTimer)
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
  { title: 'Nome', key: 'name' },
  { title: 'Kcal', key: 'calorie', width: 90 },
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
