<template>
  <div class="entry-row">
    <div class="entry-row__main">
      <n-text depth="3" class="entry-row__time">{{ time }}</n-text>
      <div class="entry-row__name">
        <n-text strong>{{ entry.foodName }}</n-text>
        <n-tag v-if="!entry.foodId" size="small" type="warning" round>Provvisoria</n-tag>
      </div>
    </div>

    <div class="entry-row__values">
      <template v-if="!editing">
        <n-text>{{ entry.grams }} g</n-text>
        <n-text depth="3">{{ entry.kcal === null ? '— kcal' : `${Math.round(entry.kcal)} kcal` }}</n-text>
      </template>
      <template v-else>
        <n-input-number
          v-model:value="draftGrams"
          :min="1"
          :max="5000"
          :show-button="false"
          class="entry-row__input"
          aria-label="Grammi"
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
import { NButton, NInputNumber, NTag, NText } from 'naive-ui'
import { timeKey } from '@/core/utils/dayKey'
import type { DiaryEntryDto } from '@/Interfaces/diary/DiaryDto'

const props = defineProps<{ entry: DiaryEntryDto }>()

const emit = defineEmits<{
  'update-grams': [entry: DiaryEntryDto, grams: number]
  delete: [entry: DiaryEntryDto]
}>()

const editing = ref(false)
const draftGrams = ref<number | null>(null)

const time = computed(() => timeKey(new Date(props.entry.eatenAt)))
const canSave = computed(() => draftGrams.value !== null && draftGrams.value > 0)

const startEdit = () => {
  draftGrams.value = props.entry.grams
  editing.value = true
}

const save = () => {
  if (draftGrams.value === null) return
  emit('update-grams', props.entry, draftGrams.value)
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
  flex: 0 1 180px;
}

.entry-row__input {
  width: 120px;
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
