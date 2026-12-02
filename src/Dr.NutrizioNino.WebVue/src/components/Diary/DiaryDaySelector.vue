<template>
  <div class="day-selector">
    <n-button class="touch-target" aria-label="Giorno precedente" @click="emit('shift', -1)">
      ‹
    </n-button>
    <div class="day-selector__center">
      <n-date-picker
        :value="pickerValue"
        type="date"
        format="dd/MM/yyyy"
        :actions="['now']"
        class="day-selector__picker"
        aria-label="Scegli il giorno"
        @update:value="onPick"
      />
      <n-text depth="3" class="day-selector__label">{{ label }}</n-text>
    </div>
    <n-button class="touch-target" aria-label="Giorno successivo" @click="emit('shift', 1)">
      ›
    </n-button>
    <n-button class="touch-target" :disabled="isToday" @click="emit('today')">Oggi</n-button>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NButton, NDatePicker, NText } from 'naive-ui'
import { formatDayLabel, parseDayKey, todayKey, toDayKey } from '@/core/utils/dayKey'

const props = defineProps<{ day: string }>()

const emit = defineEmits<{
  shift: [delta: number]
  today: []
  select: [day: string]
}>()

const pickerValue = computed(() => parseDayKey(props.day).getTime())
const label = computed(() => formatDayLabel(props.day))
const isToday = computed(() => props.day === todayKey())

const onPick = (value: number | null) => {
  if (value !== null) emit('select', toDayKey(new Date(value)))
}
</script>

<style scoped>
.day-selector {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.day-selector__center {
  display: flex;
  flex-direction: column;
  gap: 4px;
  flex: 1;
  min-width: 160px;
}

.day-selector__label {
  text-transform: capitalize;
}

.touch-target {
  min-height: 44px;
  min-width: 44px;
}

.day-selector__picker :deep(.n-input) {
  min-height: 44px;
}
</style>
