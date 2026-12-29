<template>
  <n-card title="Da riconciliare" size="small">
    <n-text depth="3" class="unresolved__hint">
      Voci registrate con un nome libero: scegli l'alimento corrispondente per includerle nei totali.
    </n-text>
    <div v-for="entry in entries" :key="entry.id" class="unresolved__row">
      <div class="unresolved__info">
        <n-text strong>{{ entry.foodName }}</n-text>
        <n-tag size="small" type="warning" round>Provvisoria</n-tag>
        <n-text depth="3">{{ entry.grams }} g · {{ formatWhen(entry.eatenAt) }}</n-text>
      </div>
      <div class="unresolved__pick">
        <n-select
          :value="choices[entry.id] ?? null"
          :options="foodOptions"
          filterable
          placeholder="Scegli l'alimento..."
          :aria-label="`Alimento per ${entry.foodName}`"
          @update:value="(v: string | null) => (choices[entry.id] = v)"
        />
        <n-button
          type="primary"
          class="touch-target"
          :disabled="!choices[entry.id]"
          @click="confirm(entry)"
        >
          Associa
        </n-button>
      </div>
    </div>
  </n-card>
</template>

<script setup lang="ts">
import { reactive } from 'vue'
import { NButton, NCard, NSelect, NTag, NText } from 'naive-ui'
import type { DiaryEntryDto } from '@/Interfaces/diary/DiaryDto'
import type { FoodOption } from '@/modules/diary/composables/useDiaryItems'

defineProps<{
  entries: DiaryEntryDto[]
  foodOptions: FoodOption[]
}>()

const emit = defineEmits<{
  reconcile: [entry: DiaryEntryDto, foodId: string]
}>()

const choices = reactive<Record<string, string | null>>({})

const formatWhen = (iso: string): string =>
  new Date(iso).toLocaleString('it-IT', { dateStyle: 'short', timeStyle: 'short' })

const confirm = (entry: DiaryEntryDto) => {
  const foodId = choices[entry.id]
  if (foodId) emit('reconcile', entry, foodId)
}
</script>

<style scoped>
.unresolved__hint {
  display: block;
  margin-bottom: 12px;
}

.unresolved__row {
  display: flex;
  flex-wrap: wrap;
  gap: 8px 16px;
  align-items: center;
  padding: 8px 0;
  border-bottom: 1px solid var(--c-panel-line);
}

.unresolved__info {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  flex: 1 1 240px;
}

.unresolved__pick {
  display: flex;
  gap: 8px;
  flex: 1 1 300px;
}

.unresolved__pick :deep(.n-select) {
  flex: 1;
  min-width: 0;
}

.touch-target {
  min-height: var(--hit-target-min);
  min-width: var(--hit-target-min);
}
</style>
