<template>
  <n-card title="Aggiungi voce" size="small">
    <n-form label-placement="top" @submit.prevent="submit">
      <n-form-item label="Tipo di voce">
        <n-radio-group v-model:value="mode" name="entry-mode">
          <n-radio-button value="food">Alimento o ricetta in anagrafica</n-radio-button>
          <n-radio-button value="text">Testo libero</n-radio-button>
        </n-radio-group>
      </n-form-item>

      <n-form-item v-if="mode === 'food'" label="Alimento o ricetta">
        <ItemPicker v-model="itemSelection" :items="items" @select="onItemSelect" />
      </n-form-item>
      <n-form-item v-else label="Descrizione">
        <n-input
          v-model:value="foodName"
          maxlength="100"
          placeholder="Es. pizza al taglio"
          :input-props="{ 'aria-label': 'Descrizione della voce' }"
        />
      </n-form-item>

      <MeasureInput
        v-model:quantity="quantity"
        v-model:measure-id="measureId"
        :measures="measures"
      />

      <div class="entry-form__row">
        <n-form-item label="Sezione" class="entry-form__cell">
          <n-select
            v-model:value="selectedSectionId"
            :options="sectionOptions"
            clearable
            placeholder="Automatica dall'ora"
            aria-label="Sezione"
          />
        </n-form-item>
        <n-form-item label="Ora" class="entry-form__cell">
          <n-time-picker v-model:formatted-value="time" format="HH:mm" value-format="HH:mm" />
        </n-form-item>
      </div>

      <n-button
        type="primary"
        attr-type="submit"
        class="touch-target"
        :disabled="!canSubmit"
        :loading="isSubmitting"
      >
        Aggiungi
      </n-button>
    </n-form>
  </n-card>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import {
  NButton,
  NCard,
  NForm,
  NFormItem,
  NInput,
  NRadioButton,
  NRadioGroup,
  NSelect,
  NTimePicker
} from 'naive-ui'
import { timeKey, toIsoWithOffset } from '@/core/utils/dayKey'
import ItemPicker from '@/components/Diary/ItemPicker.vue'
import MeasureInput from '@/components/Measures/MeasureInput.vue'
import type { CreateDiaryEntryRequest } from '@/Interfaces/diary/DiaryDto'
import type { DiaryItemDto } from '@/Interfaces/diary/DiaryItemDto'
import type { SimulationSectionDto } from '@/Interfaces/sectionConfigs/SectionConfigDto'

const props = defineProps<{
  day: string
  items: DiaryItemDto[]
  sections: SimulationSectionDto[]
  isSubmitting: boolean
  /** Sezione preselezionata dall'esterno (es. bottone + sulla riga sezione) */
  sectionId?: string | null
}>()

const emit = defineEmits<{
  submit: [request: CreateDiaryEntryRequest]
}>()

const mode = ref<'food' | 'text'>('food')
const itemSelection = ref<string | null>(null)
const selectedItem = ref<DiaryItemDto | null>(null)
const foodName = ref('')
const quantity = ref<number | null>(null)
const measureId = ref<string | null>(null)
const selectedSectionId = ref<string | null>(null)
const time = ref(timeKey(new Date()))

watch(
  () => props.sectionId,
  (value) => {
    if (value) selectedSectionId.value = value
  }
)

const sectionOptions = computed(() => props.sections.map((s) => ({ label: s.name, value: s.id })))

const measures = computed(() => (mode.value === 'food' ? (selectedItem.value?.measures ?? []) : []))

// Misura predefinita = ultima usata per questa sorgente, altrimenti grammi
const onItemSelect = (item: DiaryItemDto | null) => {
  selectedItem.value = item
  measureId.value = item?.lastMeasureId ?? null
  quantity.value = null
}

// Il testo libero non ha misure: si torna ai grammi
watch(mode, () => {
  measureId.value = null
})

const canSubmit = computed(() => {
  const hasSource =
    mode.value === 'food' ? selectedItem.value !== null : foodName.value.trim().length > 0
  return hasSource && quantity.value !== null && quantity.value > 0 && !!time.value
})

const submit = () => {
  if (!canSubmit.value || quantity.value === null) return
  const item = mode.value === 'food' ? selectedItem.value : null
  const request: CreateDiaryEntryRequest = {
    eatenAt: toIsoWithOffset(props.day, time.value),
    foodId: item?.type === 'food' ? item.id : null,
    recipeId: item?.type === 'recipe' ? item.id : null,
    foodName: mode.value === 'text' ? foodName.value.trim() : null,
    sectionId: selectedSectionId.value
  }
  // Con misura il server calcola i grammi: inviamo solo misura e quantità
  if (measureId.value) {
    request.measureId = measureId.value
    request.measureQuantity = quantity.value
  } else {
    request.grams = quantity.value
  }
  emit('submit', request)
  itemSelection.value = null
  selectedItem.value = null
  foodName.value = ''
  measureId.value = null
  quantity.value = null
}
</script>

<style scoped>
.entry-form__row {
  display: flex;
  flex-wrap: wrap;
  gap: 0 16px;
}

.entry-form__cell {
  flex: 1 1 160px;
}

.touch-target {
  min-height: var(--hit-target-min);
  min-width: var(--hit-target-min);
}
</style>
