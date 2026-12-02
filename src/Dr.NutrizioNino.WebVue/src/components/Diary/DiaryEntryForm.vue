<template>
  <n-card title="Aggiungi voce" size="small">
    <n-form label-placement="top" @submit.prevent="submit">
      <n-form-item label="Tipo di voce">
        <n-radio-group v-model:value="mode" name="entry-mode">
          <n-radio-button value="food">Alimento in anagrafica</n-radio-button>
          <n-radio-button value="text">Testo libero</n-radio-button>
        </n-radio-group>
      </n-form-item>

      <n-form-item v-if="mode === 'food'" label="Alimento">
        <n-select
          v-model:value="foodId"
          :options="foodOptions"
          filterable
          clearable
          placeholder="Cerca un alimento..."
          aria-label="Alimento"
        />
      </n-form-item>
      <n-form-item v-else label="Descrizione">
        <n-input
          v-model:value="foodName"
          maxlength="100"
          placeholder="Es. pizza al taglio"
          aria-label="Descrizione della voce"
        />
      </n-form-item>

      <div class="entry-form__row">
        <n-form-item label="Grammi" class="entry-form__cell">
          <n-input-number v-model:value="grams" :min="1" :max="5000" :show-button="false" />
        </n-form-item>
        <n-form-item label="Sezione" class="entry-form__cell">
          <n-select
            v-model:value="sectionId"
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
import { computed, ref } from 'vue'
import {
  NButton,
  NCard,
  NForm,
  NFormItem,
  NInput,
  NInputNumber,
  NRadioButton,
  NRadioGroup,
  NSelect,
  NTimePicker
} from 'naive-ui'
import { timeKey, toIsoWithOffset } from '@/core/utils/dayKey'
import type { CreateDiaryEntryRequest } from '@/Interfaces/diary/DiaryDto'
import type { SimulationSectionDto } from '@/Interfaces/sectionConfigs/SectionConfigDto'
import type { FoodOption } from '@/modules/diary/composables/useDiaryFoodOptions'

const props = defineProps<{
  day: string
  foodOptions: FoodOption[]
  sections: SimulationSectionDto[]
  isSubmitting: boolean
}>()

const emit = defineEmits<{
  submit: [request: CreateDiaryEntryRequest]
}>()

const mode = ref<'food' | 'text'>('food')
const foodId = ref<string | null>(null)
const foodName = ref('')
const grams = ref<number | null>(null)
const sectionId = ref<string | null>(null)
const time = ref(timeKey(new Date()))

const sectionOptions = computed(() => props.sections.map((s) => ({ label: s.name, value: s.id })))

const canSubmit = computed(() => {
  const hasFood = mode.value === 'food' ? foodId.value !== null : foodName.value.trim().length > 0
  return hasFood && grams.value !== null && grams.value > 0 && !!time.value
})

const submit = () => {
  if (!canSubmit.value || grams.value === null) return
  emit('submit', {
    eatenAt: toIsoWithOffset(props.day, time.value),
    foodId: mode.value === 'food' ? foodId.value : null,
    foodName: mode.value === 'text' ? foodName.value.trim() : null,
    grams: grams.value,
    sectionId: sectionId.value
  })
  foodId.value = null
  foodName.value = ''
  grams.value = null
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
  min-height: 44px;
  min-width: 44px;
}
</style>
