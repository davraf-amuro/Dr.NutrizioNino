<template>
  <n-data-table
    v-if="!isMobile"
    v-bind="$attrs"
    :columns="columns"
    :data="data"
    :row-key="rowKey"
    :row-props="rowProps"
    :checked-row-keys="checkedRowKeys"
    :remote="remote"
    :pagination="pagination"
    :loading="loading"
    :scroll-x="scrollX"
    :aria-label="label"
    :bordered="true"
    :single-line="true"
    @update:page="(p: number) => emit('update:page', p)"
    @update:checked-row-keys="(keys: RowKey[]) => emit('update:checkedRowKeys', keys)"
  >
    <!-- Durante il caricamento "nessun dato" sarebbe falso -->
    <template #empty>
      <slot v-if="!loading" name="empty"><EmptyState title="Nessun dato." /></slot>
    </template>
  </n-data-table>

  <!-- Smartphone: stesse colonne e stesse azioni, una card per riga -->
  <div v-else class="cards">
    <n-select
      v-if="sortOptions.length"
      v-model:value="sortValue"
      :options="sortOptions"
      placeholder="Ordina per"
      clearable
      :aria-label="`Ordina: ${label}`"
    />
    <n-checkbox
      v-if="selectable && visibleRows.length"
      :checked="allChecked"
      :indeterminate="someChecked && !allChecked"
      @update:checked="toggleAll"
    >
      Seleziona tutti in questa pagina
    </n-checkbox>
    <div v-if="hasContent(countText)" class="cards__count">
      <CellContent :content="countText" />
    </div>
    <n-spin :show="!!loading">
      <ul class="cards__list" :aria-label="label">
        <li
          v-for="{ row, index } in visibleRows"
          :key="rowKey(row)"
          v-bind="rowProps?.(row, index)"
          class="cards__item"
        >
          <div class="cards__head">
            <n-checkbox
              v-if="selectable"
              :checked="isChecked(row)"
              :aria-label="`Seleziona ${titleText(row)}`"
              @update:checked="(value: boolean) => toggleRow(row, value)"
            />
            <div class="cards__title">
              <CellContent v-if="titleColumn" :content="cellOf(titleColumn, row, index)" />
            </div>
          </div>
          <dl class="cards__fields">
            <template v-for="column in fieldColumns" :key="column.key">
              <div v-if="hasContent(cellOf(column, row, index))" class="cards__field">
                <dt>{{ titleOf(column) }}</dt>
                <dd><CellContent :content="cellOf(column, row, index)" /></dd>
              </div>
            </template>
          </dl>
          <div v-if="actionsColumn" class="cards__actions">
            <CellContent :content="cellOf(actionsColumn, row, index)" />
          </div>
        </li>
      </ul>
      <slot v-if="!data.length && !loading" name="empty">
        <EmptyState title="Nessun dato." />
      </slot>
    </n-spin>
    <n-pagination
      v-if="pageCount > 1"
      :page="currentPage"
      :page-count="pageCount"
      :page-slot="5"
      size="small"
      @update:page="changePage"
    />
  </div>
</template>

<script setup lang="ts" generic="T extends object">
import { computed, ref, watch, type HTMLAttributes, type VNodeChild } from 'vue'
import {
  NCheckbox,
  NDataTable,
  NPagination,
  NSelect,
  NSpin,
  type DataTableBaseColumn,
  type DataTableColumns,
  type PaginationProps
} from 'naive-ui'
import EmptyState from '@/components/shared/EmptyState.vue'
import { MOBILE_QUERY, useMediaQuery } from '@/core/composables/useMediaQuery'

type RowKey = string | number

const ACTIONS_KEY = 'actions'

defineOptions({ inheritAttrs: false })

const props = withDefaults(
  defineProps<{
    /** Colonne di n-data-table; quella con key "actions" diventa il piede della card. */
    columns: DataTableColumns<T>
    data: T[]
    rowKey: (row: T) => RowKey
    /** Nome accessibile della tabella o dell'elenco. */
    label: string
    /** Colonna usata come titolo della card (default: "name", altrimenti la prima). */
    titleKey?: string
    pagination?: false | PaginationProps
    remote?: boolean
    loading?: boolean
    scrollX?: number
    checkedRowKeys?: RowKey[]
    rowProps?: (row: T, index: number) => HTMLAttributes
  }>(),
  {
    titleKey: 'name',
    pagination: false,
    scrollX: undefined,
    checkedRowKeys: undefined,
    rowProps: undefined
  }
)

const emit = defineEmits<{
  'update:page': [page: number]
  'update:checkedRowKeys': [keys: RowKey[]]
}>()

const isMobile = useMediaQuery(MOBILE_QUERY)

const CellContent = (p: { content: VNodeChild }) => p.content
CellContent.props = ['content']

// ── Colonne ───────────────────────────────────────────────────
const baseColumns = computed(() =>
  props.columns.filter((c): c is DataTableBaseColumn<T> => 'key' in c && !('children' in c))
)
const selectable = computed(() => props.columns.some((c) => c.type === 'selection'))
const actionsColumn = computed(() => baseColumns.value.find((c) => c.key === ACTIONS_KEY))
const titleColumn = computed(
  () => baseColumns.value.find((c) => c.key === props.titleKey) ?? baseColumns.value[0]
)
const fieldColumns = computed(() =>
  baseColumns.value.filter((c) => c !== actionsColumn.value && c !== titleColumn.value)
)

const titleOf = (column: DataTableBaseColumn<T>): string =>
  typeof column.title === 'string' ? column.title : String(column.key)

const rawValue = (row: T, key: string | number): unknown => (row as Record<string, unknown>)[key]

const cellOf = (column: DataTableBaseColumn<T>, row: T, index: number): VNodeChild =>
  column.render
    ? (column.render(row, index) as VNodeChild)
    : (rawValue(row, column.key) as VNodeChild)

const hasContent = (content: VNodeChild): boolean =>
  content !== null && content !== undefined && content !== ''

const titleText = (row: T): string => String(rawValue(row, titleColumn.value?.key ?? '') ?? '')

// ── Ordinamento (sulla griglia lo fa n-data-table) ────────────
const sortableColumns = computed(() =>
  baseColumns.value.filter((c) => typeof c.sorter === 'function' || c.sorter === 'default')
)
const sortOptions = computed(() =>
  sortableColumns.value.flatMap((c) => [
    { label: `${titleOf(c)}: crescente`, value: `${c.key}:ascend` },
    { label: `${titleOf(c)}: decrescente`, value: `${c.key}:descend` }
  ])
)
const defaultSorted = baseColumns.value.find((c) => c.defaultSortOrder)
const sortValue = ref<string | null>(
  defaultSorted ? `${defaultSorted.key}:${defaultSorted.defaultSortOrder}` : null
)

const compareDefault = (a: unknown, b: unknown): number =>
  typeof a === 'number' && typeof b === 'number'
    ? a - b
    : String(a ?? '').localeCompare(String(b ?? ''))

const sortedData = computed<T[]>(() => {
  const [key, order] = sortValue.value?.split(':') ?? []
  const column = sortableColumns.value.find((c) => String(c.key) === key)
  if (!column) return props.data
  const { sorter } = column
  const compare =
    typeof sorter === 'function'
      ? (sorter as (a: T, b: T) => number)
      : (a: T, b: T) => compareDefault(rawValue(a, column.key), rawValue(b, column.key))
  const direction = order === 'descend' ? -1 : 1
  return [...props.data].sort((a, b) => direction * compare(a, b))
})

// ── Paginazione: remota (la fa il backend) o locale ───────────
const localPage = ref(1)
const pageSize = computed(() => (props.pagination ? (props.pagination.pageSize ?? 0) : 0))
const totalItems = computed(() =>
  props.remote && props.pagination ? (props.pagination.itemCount ?? 0) : props.data.length
)
const pageCount = computed(() =>
  pageSize.value ? Math.ceil(totalItems.value / pageSize.value) : 1
)
const currentPage = computed(() =>
  props.remote && props.pagination ? (props.pagination.page ?? 1) : localPage.value
)
// Il conteggio della griglia ("N alimenti") serve anche quando la pagina è una sola
const countText = computed<VNodeChild>(() => {
  if (!props.pagination || !props.pagination.prefix) return null
  const start = (currentPage.value - 1) * pageSize.value
  return props.pagination.prefix({
    startIndex: start,
    endIndex: Math.min(start + pageSize.value, totalItems.value) - 1,
    page: currentPage.value,
    pageSize: pageSize.value,
    pageCount: pageCount.value,
    itemCount: totalItems.value
  })
})
watch(pageCount, (count) => {
  if (localPage.value > count) localPage.value = Math.max(1, count)
})

const visibleRows = computed(() => {
  const rows = sortedData.value.map((row, index) => ({ row, index }))
  if (props.remote || !pageSize.value) return rows
  const start = (localPage.value - 1) * pageSize.value
  return rows.slice(start, start + pageSize.value)
})

const changePage = (page: number) => {
  if (!props.remote) localPage.value = page
  emit('update:page', page)
}

// ── Selezione ─────────────────────────────────────────────────
const isChecked = (row: T): boolean => props.checkedRowKeys?.includes(props.rowKey(row)) ?? false

// Come la casella d'intestazione della griglia: agisce sulla pagina, le altre restano scelte
const allChecked = computed(() => visibleRows.value.every(({ row }) => isChecked(row)))
const someChecked = computed(() => visibleRows.value.some(({ row }) => isChecked(row)))

const toggleAll = (checked: boolean) => {
  const pageKeys = visibleRows.value.map(({ row }) => props.rowKey(row))
  const others = (props.checkedRowKeys ?? []).filter((k) => !pageKeys.includes(k))
  emit('update:checkedRowKeys', checked ? [...others, ...pageKeys] : others)
}

const toggleRow = (row: T, checked: boolean) => {
  const key = props.rowKey(row)
  const others = (props.checkedRowKeys ?? []).filter((k) => k !== key)
  emit('update:checkedRowKeys', checked ? [...others, key] : others)
}
</script>

<style scoped>
.cards {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-3);
}

.cards__count {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.cards__list {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-3);
  padding: 0;
  list-style: none;
}

.cards__item {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-3);
  padding: var(--nutri-space-3);
  border: 1px solid var(--c-panel-line);
  border-radius: var(--nutri-radius-card);
  background: var(--c-surface);
}

.cards__head {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-3);
}

.cards__title {
  min-width: 0;
  font-size: 16px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.cards__fields {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-2);
}

.cards__fields:empty {
  display: none;
}

.cards__field {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: var(--nutri-space-4);
}

.cards__field dt {
  flex-shrink: 0;
  color: var(--c-ink-muted);
  font-size: 13px;
}

.cards__field dd {
  min-width: 0;
  text-align: right;
  overflow-wrap: anywhere;
}

.cards__actions {
  padding-top: var(--nutri-space-3);
  border-top: 1px solid var(--c-panel-line);
}
</style>
