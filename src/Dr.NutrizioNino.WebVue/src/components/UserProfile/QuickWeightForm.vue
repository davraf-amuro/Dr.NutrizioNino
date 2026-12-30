<template>
  <form class="quick-weight" @submit.prevent="save">
    <label :for="inputId">Peso di oggi</label>
    <div class="quick-weight__row">
      <n-input-number
        v-model:value="draft"
        :min="MIN_KG"
        :max="MAX_KG"
        :precision="1"
        :show-button="false"
        :input-props="{ id: inputId, inputmode: 'decimal' }"
        class="quick-weight__input"
      >
        <template #suffix>kg</template>
      </n-input-number>
      <n-button type="primary" attr-type="submit" :loading="saving" :disabled="draft === null">Registra peso</n-button>
    </div>
  </form>
</template>

<script setup lang="ts">
import { ref, useId, watch } from 'vue'
import { NButton, NInputNumber, useMessage } from 'naive-ui'
import { addWeight } from '@/modules/userProfile/api/userProfile.api'

// Stessi limiti di AddWeightRequestValidator
const MIN_KG = 20
const MAX_KG = 400

const props = defineProps<{ lastWeight: number | null }>()
const emit = defineEmits<{ saved: [] }>()

const message = useMessage()
const inputId = `peso-rapido-${useId()}`
const draft = ref<number | null>(props.lastWeight)
const saving = ref(false)

watch(
  () => props.lastWeight,
  (weight) => {
    draft.value = weight
  }
)

async function save(): Promise<void> {
  if (draft.value === null) return
  saving.value = true
  try {
    await addWeight(draft.value)
    message.success('Peso registrato')
    emit('saved')
  } catch {
    message.error('Errore nella registrazione del peso')
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.quick-weight {
  display: grid;
  gap: 6px;
}

.quick-weight__row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nutri-space-2);
}

.quick-weight__input {
  width: 140px;
}
</style>
