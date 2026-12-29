<template>
  <div class="food-list">
    <n-card size="small">
      <div class="food-filters" role="search" aria-label="Filtri alimenti">
        <n-input
          v-model:value="filter.name"
          placeholder="Nome..."
          clearable
          :input-props="{ 'aria-label': 'Filtra per nome' }"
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
        <div class="food-filters__actions">
          <n-button type="primary" :loading="isLoading" @click="onSearch">Filtra</n-button>
          <n-button secondary :disabled="!canClear" @click="onClear">Pulisci</n-button>
        </div>
      </div>
    </n-card>

    <div class="food-list__compare">
      <span class="food-list__hint">Seleziona almeno due alimenti per confrontarli.</span>
      <n-button type="info" secondary :disabled="checkedRowKeys.length < 2" @click="onCompare">
        Confronta ({{ checkedRowKeys.length }})
      </n-button>
    </div>

    <ResponsiveTable
      :columns="columns"
      :data="foods"
      :row-key="(row: FoodDashboardDto) => row.id"
      :row-props="rowProps"
      :checked-row-keys="checkedRowKeys"
      remote
      :pagination="pagination"
      :loading="isLoading"
      :scroll-x="TABLE_MIN_WIDTH"
      label="Lista alimenti"
      @update:checked-row-keys="onCheckedChange"
      @update:page="(p: number) => emit('update:page', p)"
    >
      <template #empty>
        <EmptyState icon="food" :title="emptyText" />
      </template>
    </ResponsiveTable>
  </div>
</template>

<script setup lang="ts">
import { computed, h, ref, type Ref } from 'vue'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { hasFoodDashboardCriteria, type FoodDashboardFilter } from '@/Interfaces/foods/FoodDashboardFilter'
import { DASHBOARD_PAGE_SIZE } from '@/Interfaces/PagedResult'
import type { Brand } from '@/Interfaces/Brand'
import type { Category } from '@/Interfaces/Category'
import type { Supermarket } from '@/Interfaces/Supermarket'
import { RouterLink } from 'vue-router'
import EmptyState from '@/components/shared/EmptyState.vue'
import OwnerMark from '@/components/shared/OwnerMark.vue'
import ResponsiveTable from '@/components/shared/ResponsiveTable.vue'
import { formatNumber } from '@/modules/diary/diaryAnalysis'
import { NButton, NCard, NInput, NSelect, NSpace, NTag, type DataTableColumns, type SelectOption } from 'naive-ui'

/** Sotto questa larghezza la griglia scorre nel proprio contenitore. */
const TABLE_MIN_WIDTH = 1160

const props = defineProps<{
  foods: FoodDashboardDto[]
  brands: Brand[]
  categories: Category[]
  supermarkets: Supermarket[]
  /** Pagina corrente (da 1) e totale degli alimenti filtrati: la paginazione la fa il backend. */
  page: number
  itemCount: number
  /** Vero se alla griglia è applicato almeno un filtro. */
  isFiltered: boolean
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
  'update:page': [page: number]
}>()

// Il filtro vive nel composable: la lista si smonta durante creazione e modifica
const filter = defineModel<FoodDashboardFilter>('filter', { required: true })

const toOptions = (items: { id: string; name: string }[]): SelectOption[] =>
  items.map((item) => ({ label: item.name, value: item.id }))

const brandOptions = computed(() => toOptions(props.brands))
const categoryOptions = computed(() => toOptions(props.categories))
const supermarketOptions = computed(() => toOptions(props.supermarkets))

const pagination = computed(() => ({
  page: props.page,
  pageSize: DASHBOARD_PAGE_SIZE,
  itemCount: props.itemCount,
  prefix: () => `${props.itemCount} alimenti`
}))

const emptyText = computed(() =>
  props.isFiltered ? 'Nessun alimento corrisponde ai filtri.' : 'Nessun alimento.'
)

// Pulisci serve se c'è qualcosa da azzerare: un criterio nella barra o un filtro applicato
const canClear = computed(() => hasFoodDashboardCriteria(filter.value) || props.isFiltered)

function onClear() {
  clearSelection()
  emit('clear')
}

function onSearch() {
  clearSelection()
  emit('search')
}

// Righe spuntate per il confronto, anche di pagine diverse: la pagina corrente non le contiene tutte
const checkedRowKeys = ref<string[]>([])
const selectedRows: Ref<Map<string, FoodDashboardDto>> = ref(new Map())

function onCheckedChange(keys: Array<string | number>) {
  const ids = keys.map(String)
  const next = new Map<string, FoodDashboardDto>()
  for (const id of ids) {
    const row = selectedRows.value.get(id) ?? props.foods.find((f) => f.id === id)
    if (row) next.set(id, row)
  }
  selectedRows.value = next
  checkedRowKeys.value = ids
}

function clearSelection() {
  checkedRowKeys.value = []
  selectedRows.value = new Map()
}

function onCompare() {
  emit('compare', [...selectedRows.value.values()])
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
    render: (row) => h(OwnerMark, { isOwner: row.isOwner })
  },
  { title: 'Nome', key: 'name', minWidth: 180 },
  { title: 'Kcal', key: 'calorie', width: 80, render: (row) => formatNumber(row.calorie) },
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
  { title: 'Marca', key: 'brandDescription', minWidth: 120 },
  {
    title: 'Categorie',
    key: 'categoriesText',
    minWidth: 130,
    render: (row) => {
      if (!row.categoriesText) return null
      const names = row.categoriesText.split(', ')
      return h(NSpace, { size: 4, wrap: true }, () =>
        names.map((name) => h(NTag, { size: 'small' }, { default: () => name }))
      )
    }
  },
  { title: 'Quantità', key: 'quantity', width: 90, render: (row) => `${row.quantity} ${row.abbreviation ?? ''}` },
  {
    title: 'Supermercati',
    key: 'supermarketsText',
    minWidth: 130,
    render: (row) => {
      if (!row.supermarketsText) return null
      const names = row.supermarketsText.split(', ')
      return h(NSpace, { size: 4, wrap: true }, () =>
        names.map((name) => h(NTag, { size: 'small', bordered: false }, { default: () => name }))
      )
    }
  },
  {
    title: 'Azioni',
    // Sempre visibili anche quando la tabella scorre
    fixed: 'right',
    key: 'actions',
    width: 240,
    render: (row) =>
      h(NSpace, { size: 'small' }, () => [
        h(NButton, { size: 'small', type: 'primary', secondary: true, onClick: () => emit('edit', row) }, { default: () => 'Modifica' }),
        h(NButton, { size: 'small', onClick: () => emit('clone', row.id) }, { default: () => 'Clona' }),
        h(NButton, { size: 'small', type: 'error', tertiary: true, onClick: () => emit('delete', row) }, { default: () => 'Elimina' })
      ])
  }
]
</script>

<style scoped>
.food-list {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
  min-width: 0;
}

.food-filters {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
  align-items: center;
  gap: var(--nutri-space-3);
}

.food-filter {
  min-width: 0;
}

.food-filters__actions {
  display: flex;
  gap: var(--nutri-space-2);
}

.food-list__compare {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--nutri-space-3);
}

.food-list__hint {
  color: var(--c-ink-muted);
  font-size: 13px;
}

/* Il link è reso dentro le celle della tabella, fuori dallo scope del componente */
.food-list :deep(.issue-badge-link) {
  display: inline-flex;
  align-items: center;
  min-height: 32px;
  text-decoration: none;
}

@media (max-width: 767px) {
  .food-filters {
    grid-template-columns: 1fr;
  }

  .food-filters__actions > * {
    flex: 1;
  }
}
</style>
