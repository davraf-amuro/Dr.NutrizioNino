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
import { longDayLabel, percentOfTarget } from '@/modules/diary/diaryAnalysis'

const props = defineProps<{ days: DiaryDaySummaryDto[]; target: DiaryTargetDto | null }>()
const emit = defineEmits<{ open: [day: string] }>()

const COL_WIDTH_ENTRIES = 160
const COL_WIDTH_ACTIONS = 100

const kcalLabel = (row: DiaryDaySummaryDto): string => {
  const base = String(Math.round(row.kcal))
  const percent = percentOfTarget(row.kcal, props.target?.kcal)
  return percent === null ? base : `${base} · ${percent}%`
}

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
    render: (row) => h('span', kcalLabel(row))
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
