<template>
  <n-select
    :value="modelValue"
    :options="options"
    :render-label="renderLabel"
    filterable
    clearable
    placeholder="Cerca un alimento o una ricetta..."
    aria-label="Alimento o ricetta"
    @update:value="onUpdate"
  />
</template>

<script setup lang="ts">
import { computed, h } from 'vue'
import { NSelect, NTag } from 'naive-ui'
import type { SelectGroupOption, SelectOption } from 'naive-ui'
import type { DiaryItemDto } from '@/Interfaces/diary/DiaryItemDto'
import { itemKey } from '@/modules/diary/composables/useDiaryItems'

const props = defineProps<{
  items: DiaryItemDto[]
  /** Chiave `tipo:id` dell'elemento scelto, oppure null */
  modelValue: string | null
}>()

const emit = defineEmits<{
  'update:modelValue': [key: string | null]
  select: [item: DiaryItemDto | null]
}>()

const toOption = (item: DiaryItemDto): SelectOption => ({
  label: item.detail ? `${item.name} — ${item.detail}` : item.name,
  value: itemKey(item.type, item.id),
  type: item.type
})

const options = computed<SelectGroupOption[]>(() => {
  const foods = props.items.filter((i) => i.type === 'food').map(toOption)
  const recipes = props.items.filter((i) => i.type === 'recipe').map(toOption)
  const groups: SelectGroupOption[] = []
  if (foods.length) groups.push({ type: 'group', label: 'Alimenti', key: 'foods', children: foods })
  if (recipes.length) {
    groups.push({ type: 'group', label: 'Ricette', key: 'recipes', children: recipes })
  }
  return groups
})

// Il tipo è sempre indicato con testo, non solo con la posizione nel gruppo
const renderLabel = (option: SelectOption) => {
  const label = String(option.label ?? '')
  if (option.type !== 'recipe') return label
  return h('span', [label, ' ', h(NTag, { size: 'small', round: true, type: 'info' }, () => 'ricetta')])
}

const onUpdate = (key: string | null) => {
  emit('update:modelValue', key)
  emit('select', key ? (props.items.find((i) => itemKey(i.type, i.id) === key) ?? null) : null)
}
</script>
