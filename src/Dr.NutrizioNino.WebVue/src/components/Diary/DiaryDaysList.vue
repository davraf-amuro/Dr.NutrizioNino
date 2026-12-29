<template>
  <n-data-table
    :columns="columns"
    :data="days"
    :row-key="(row: DiaryDaySummaryDto) => row.day"
    :single-line="false"
    :bordered="true"
    :pagination="false"
    aria-label="Lista giornate del diario"
  />
</template>

<script setup lang="ts">
import { h } from 'vue'
import { NButton, NDataTable, NSpace, NTag, type DataTableColumns } from 'naive-ui'
import type { DiaryDaySummaryDto } from '@/Interfaces/diary/DiaryAnalysisDto'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import { GRAM_UNIT, KCAL_UNIT, longDayLabel } from '@/modules/diary/diaryAnalysis'

const props = defineProps<{ days: DiaryDaySummaryDto[]; target: DiaryTargetDto | null }>()
const emit = defineEmits<{ open: [day: string] }>()

const COL_WIDTH_ENTRIES = 160
const COL_WIDTH_ACTIONS = 100
const COL_MIN_WIDTH_PROGRESS = 200
const MACRO_STACK_STYLE = 'display:flex;flex-direction:column;gap:6px'

// Macro mostrati in colonna: etichetta, chiave del totale nella riga e dell'obiettivo
const MACROS = [
  { label: 'Carboidrati', value: 'carbs', target: 'carbs' },
  { label: 'Proteine', value: 'protein', target: 'protein' },
  { label: 'Grassi', value: 'fat', target: 'fat' }
] as const

const columns: DataTableColumns<DiaryDaySummaryDto> = [
  {
    title: 'Giorno',
    key: 'day',
    sorter: (a, b) => a.day.localeCompare(b.day),
    render: (row) => h('span', longDayLabel(row.day))
  },
  {
    title: 'Kcal',
    key: 'kcal',
    sorter: (a, b) => a.kcal - b.kcal,
    minWidth: COL_MIN_WIDTH_PROGRESS,
    render: (row) =>
      h(MacroProgress, {
        label: 'Kcal',
        value: row.kcal,
        target: props.target?.kcal,
        unit: KCAL_UNIT,
        compact: true
      })
  },
  {
    title: 'Macro',
    key: 'macros',
    minWidth: COL_MIN_WIDTH_PROGRESS,
    render: (row) =>
      h(
        'div',
        { style: MACRO_STACK_STYLE },
        MACROS.map((m) =>
          h(MacroProgress, {
            label: m.label,
            value: row[m.value],
            target: props.target?.[m.target],
            unit: GRAM_UNIT,
            compact: true
          })
        )
      )
  },
  {
    title: 'Voci',
    key: 'entryCount',
    width: COL_WIDTH_ENTRIES,
    render: (row) =>
      h(NSpace, { size: 'small', align: 'center' }, {
        default: () => [
          h('span', row.entryCount),
          row.unresolvedCount > 0
            ? h(NTag, { size: 'small', round: true }, { default: () => 'provvisorie' })
            : null
        ]
      })
  },
  {
    title: 'Azioni',
    key: 'actions',
    width: COL_WIDTH_ACTIONS,
    render: (row) =>
      h(
        NButton,
        {
          size: 'small',
          secondary: true,
          'aria-label': `Apri il diario del ${longDayLabel(row.day)}`,
          onClick: () => emit('open', row.day)
        },
        { default: () => 'Apri' }
      )
  }
]
</script>
