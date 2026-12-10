<template>
  <div class="entry-row">
    <div class="entry-row__main">
      <n-text depth="3" class="entry-row__time">{{ time }}</n-text>
      <div class="entry-row__name">
        <n-text strong>{{ entry.foodName }}</n-text>
        <n-tag v-if="entry.recipeId" size="small" type="info" round>ricetta</n-tag>
        <n-tag v-else-if="!entry.foodId" size="small" type="warning" round>Provvisoria</n-tag>
      </div>
    </div>

    <div class="entry-row__values">
      <template v-if="!editing">
        <n-text>{{ amountLabel }}</n-text>
        <n-text depth="3">{{ entry.kcal === null ? '— kcal' : `${Math.round(entry.kcal)} kcal` }}</n-text>
      </template>
      <template v-else>
        <MeasureInput
          v-model:quantity="draftQuantity"
          v-model:measure-id="draftMeasureId"
          :measures="measures"
          class="entry-row__input"
        />
      </template>
    </div>

    <div class="entry-row__actions">
      <template v-if="!editing">
        <n-button class="touch-target" size="small" @click="startEdit">Modifica</n-button>
        <n-button class="touch-target" size="small" type="error" tertiary @click="emit('delete', entry)">
          Elimina
        </n-button>
      </template>
      <template v-else>
        <n-button class="touch-target" size="small" type="primary" :disabled="!canSave" @click="save">
          Salva
        </n-button>
        <n-button class="touch-target" size="small" @click="editing = false">Annulla</n-button>
      </template>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { NButton, NTag, NText } from 'naive-ui'
import MeasureInput from '@/components/Measures/MeasureInput.vue'
import { formatAmount } from '@/core/utils/formatMeasure'
import { timeKey } from '@/core/utils/dayKey'
import type { DiaryEntryDto, UpdateDiaryEntryRequest } from '@/Interfaces/diary/DiaryDto'
import type { DiaryItemDto } from '@/Interfaces/diary/DiaryItemDto'

const props = defineProps<{ entry: DiaryEntryDto; items: DiaryItemDto[] }>()

const emit = defineEmits<{
  update: [entry: DiaryEntryDto, request: UpdateDiaryEntryRequest]
  delete: [entry: DiaryEntryDto]
}>()

const editing = ref(false)
const draftQuantity = ref<number | null>(null)
const draftMeasureId = ref<string | null>(null)

const time = computed(() => timeKey(new Date(props.entry.eatenAt)))
const amountLabel = computed(() =>
  formatAmount(props.entry.grams, props.entry.measureLabel, props.entry.measureQuantity)
)

// Misure della sorgente della voce; le voci provvisorie non ne hanno
const measures = computed(() => {
  const { foodId, recipeId } = props.entry
  const source = foodId
    ? props.items.find((i) => i.type === 'food' && i.id === foodId)
    : recipeId
      ? props.items.find((i) => i.type === 'recipe' && i.id === recipeId)
      : undefined
  return source?.measures ?? []
})

const canSave = computed(() => draftQuantity.value !== null && draftQuantity.value > 0)

// Precompila misura e quantità della voce; se la misura è stata cancellata si riparte dai grammi
const startEdit = () => {
  const stillExists = measures.value.some((m) => m.id === props.entry.measureId)
  if (props.entry.measureId && props.entry.measureQuantity !== null && stillExists) {
    draftMeasureId.value = props.entry.measureId
    draftQuantity.value = props.entry.measureQuantity
  } else {
    draftMeasureId.value = null
    draftQuantity.value = props.entry.grams
  }
  editing.value = true
}

const save = () => {
  if (draftQuantity.value === null) return
  const request: UpdateDiaryEntryRequest = draftMeasureId.value
    ? { measureId: draftMeasureId.value, measureQuantity: draftQuantity.value }
    : { grams: draftQuantity.value }
  emit('update', props.entry, request)
  editing.value = false
}
</script>

<style scoped>
.entry-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px 16px;
  padding: 8px 0;
  border-bottom: 1px solid var(--color-border);
}

.entry-row__main {
  display: flex;
  align-items: center;
  gap: 12px;
  flex: 1 1 220px;
  min-width: 0;
}

.entry-row__time {
  font-variant-numeric: tabular-nums;
}

.entry-row__name {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.entry-row__values {
  display: flex;
  align-items: center;
  gap: 16px;
  flex: 0 1 260px;
}

.entry-row__input {
  width: 100%;
  min-width: 220px;
}

.entry-row__actions {
  display: flex;
  gap: 8px;
}

.touch-target {
  min-height: 44px;
  min-width: 44px;
}
</style>
