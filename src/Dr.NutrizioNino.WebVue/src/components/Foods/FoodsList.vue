<template>
  <n-space vertical>
    <n-space justify="space-between" align="end" :wrap="true">
      <n-space align="end" :wrap="true" class="food-filters">
        <n-input
          v-model:value="filter.name"
          placeholder="Nome..."
          clearable
          aria-label="Filtra per nome"
          class="food-filter"
          @keyup.enter="onSearch"
        />
        <n-select
          v-model:value="filter.brandIds"
          :options="brandOptions"
          multiple
          filterable
          clearable
          max-tag-count="responsive"
          placeholder="Marche"
          aria-label="Filtra per marca"
          class="food-filter"
        />
        <n-select
          v-model:value="filter.categoryIds"
          :options="categoryOptions"
          multiple
          filterable
          clearable
          max-tag-count="responsive"
          placeholder="Categorie"
          aria-label="Filtra per categoria"
          class="food-filter"
        />
        <n-select
          v-model:value="filter.supermarketIds"
          :options="supermarketOptions"
          multiple
          filterable
          clearable
          max-tag-count="responsive"
          placeholder="Supermercati"
          aria-label="Filtra per supermercato"
          class="food-filter"
        />
        <n-button
          type="primary"
          :disabled="!canSearch"
          :loading="isLoading"
          @click="onSearch"
        >
          Filtra
        </n-button>
        <n-button
          secondary
          :disabled="!canClear"
          @click="onClear"
        >
          Pulisci
        </n-button>
      </n-space>
      <n-button
        type="info"
        :disabled="checkedRowKeys.length < 2"
        @click="onCompare"
      >
        Confronta ({{ checkedRowKeys.length }})
      </n-button>
    </n-space>
    <n-data-table
      :columns="columns"
      :data="foods"
      :row-key="(row: FoodDashboardDto) => row.id"
      :row-props="rowProps"
      :checked-row-keys="checkedRowKeys"
      :single-line="false"
      :bordered="true"
      :pagination="false"
      aria-label="Lista alimenti"
      @update:checked-row-keys="checkedRowKeys = $event as string[]"
    >
      <template #empty>
        <n-empty :description="emptyText" />
      </template>
    </n-data-table>
  </n-space>
</template>

<script setup lang="ts">
import { computed, h, ref } from 'vue'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { hasFoodDashboardCriteria, type FoodDashboardFilter } from '@/Interfaces/foods/FoodDashboardFilter'
import type { Brand } from '@/Interfaces/Brand'
import type { Category } from '@/Interfaces/Category'
import type { Supermarket } from '@/Interfaces/Supermarket'
import { RouterLink } from 'vue-router'
import { NButton, NDataTable, NEmpty, NInput, NSelect, NSpace, NTag, type DataTableColumns, type SelectOption } from 'naive-ui'

const props = defineProps<{
  foods: FoodDashboardDto[]
  brands: Brand[]
  categories: Category[]
  supermarkets: Supermarket[]
  hasSearched: boolean
  isLoading?: boolean
  highlightId?: string | null
  issueCounts?: Record<string, number>
}>()

const emit = defineEmits<{
  edit: [food: FoodDashboardDto]
  delete: [food: FoodDashboardDto]
  compare: [foods: FoodDashboardDto[]]
  clone: [id: string]
  search: []
  clear: []
}>()

// Il filtro vive nel composable: la lista si smonta durante creazione e modifica
const filter = defineModel<FoodDashboardFilter>('filter', { required: true })

const toOptions = (items: { id: string; name: string }[]): SelectOption[] =>
  items.map((item) => ({ label: item.name, value: item.id }))

const brandOptions = computed(() => toOptions(props.brands))
const categoryOptions = computed(() => toOptions(props.categories))
const supermarketOptions = computed(() => toOptions(props.supermarkets))

const canSearch = computed(() => hasFoodDashboardCriteria(filter.value))

const emptyText = computed(() =>
  props.hasSearched ? 'Nessun alimento corrisponde ai filtri.' : 'Imposta almeno un filtro e premi Filtra.'
)

// Pulisci serve se c'è qualcosa da azzerare: un criterio o una griglia caricata
const canClear = computed(() => canSearch.value || props.foods.length > 0)

function onClear() {
  checkedRowKeys.value = []
  emit('clear')
}

function onSearch() {
  if (!canSearch.value) return
  checkedRowKeys.value = []
  emit('search')
}

const checkedRowKeys = ref<string[]>([])

function onCompare() {
  const selected = props.foods.filter((f) => checkedRowKeys.value.includes(f.id))
  emit('compare', selected)
}

const rowProps = (row: FoodDashboardDto) => ({
  'data-food-id': row.id,
  class: row.id === props.highlightId ? 'row-highlight' : undefined
})

const columns: DataTableColumns<FoodDashboardDto> = [
  { type: 'selection' },
  {
    title: 'Prop.',
    key: 'isOwner',
    width: 60,
    render: (row) => row.isOwner
      ? h(NTag, { size: 'small', type: 'success', round: true }, { default: () => '★' })
      : h('span', { style: 'color:#ccc' }, '—')
  },
  { title: 'Nome', key: 'name', sorter: 'default' },
  {
    title: 'Problemi',
    key: 'issues',
    width: 120,
    render: (row) => {
      const count = props.issueCounts?.[row.id] ?? 0
      if (!count) return null
      return h(
        RouterLink,
        { to: { path: '/food-issues', query: { foodId: row.id } }, class: 'issue-badge-link' },
        {
          default: () =>
            h(
              NTag,
              { size: 'small', type: 'warning', round: true },
              { default: () => `${count} ${count === 1 ? 'problema' : 'problemi'}` }
            )
        }
      )
    }
  },
  { title: 'Marca', key: 'brandDescription', sorter: 'default' },
  {
    title: 'Categorie',
    key: 'categoriesText',
    render: (row) => {
      if (!row.categoriesText) return null
      const names = row.categoriesText.split(', ')
      return h(NSpace, { size: 4, wrap: true }, () =>
        names.map((name) => h(NTag, { size: 'small', type: 'warning' }, { default: () => name }))
      )
    }
  },
  { title: 'UdM', key: 'abbreviation', width: 80, sorter: 'default' },
  { title: 'Quantità', key: 'quantity', width: 100, sorter: (a, b) => (a.quantity ?? 0) - (b.quantity ?? 0) },
  {
    title: 'Supermercati',
    key: 'supermarketsText',
    render: (row) => {
      if (!row.supermarketsText) return null
      const names = row.supermarketsText.split(', ')
      return h(NSpace, { size: 4, wrap: true }, () =>
        names.map((name) => h(NTag, { size: 'small', type: 'info' }, { default: () => name }))
      )
    }
  },
  {
    title: 'Azioni',
    key: 'actions',
    width: 240,
    render: (row) =>
      h(NSpace, { size: 'small' }, () => [
        h(NButton, { size: 'small', type: 'primary', onClick: () => emit('edit', row) }, { default: () => 'Modifica' }),
        h(NButton, { size: 'small', onClick: () => emit('clone', row.id) }, { default: () => 'Clona' }),
        h(NButton, { size: 'small', type: 'error', tertiary: true, onClick: () => emit('delete', row) }, { default: () => 'Elimina' })
      ])
  }
]
</script>

<style scoped>
.food-filter {
  width: 200px;
}
</style>

<style>
.issue-badge-link {
  display: inline-flex;
  align-items: center;
  min-height: 32px;
  text-decoration: none;
}

/* Global: Naive UI non usa scoped per le classi delle righe */
tr.row-highlight td {
  animation: row-flash 2.5s ease forwards;
}

@keyframes row-flash {
  0%   { background-color: rgba(99, 226, 183, 0.45); }
  70%  { background-color: rgba(99, 226, 183, 0.20); }
  100% { background-color: transparent; }
}
</style>
