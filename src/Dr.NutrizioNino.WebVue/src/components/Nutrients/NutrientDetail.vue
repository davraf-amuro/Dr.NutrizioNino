<template>
  <n-card :title="isEditMode ? 'Modifica nutriente' : 'Aggiungi nuovo nutriente'" class="detail">
    <n-form>
      <n-form-item label="Nome" path="name" :label-props="{ for: 'nutrient-name' }">
        <n-input :input-props="{ id: 'nutrient-name' }" v-model:value="localName" :maxlength="50" :disabled="isSubmitting" />
      </n-form-item>

      <n-form-item label="Ordine" path="positionOrder" :label-props="{ for: 'nutrient-positionOrder' }">
        <n-input-number :input-props="{ id: 'nutrient-positionOrder' }" v-model:value="localPositionOrder" :min="0" :disabled="isSubmitting" style="width: 100%" />
      </n-form-item>

      <n-form-item label="Quantità default" path="defaultQuantity" :label-props="{ for: 'nutrient-defaultQuantity' }">
        <n-input-number :input-props="{ id: 'nutrient-defaultQuantity' }" v-model:value="localDefaultQuantity" :min="0" :precision="2" :disabled="isSubmitting" style="width: 100%" />
      </n-form-item>

      <n-form-item label="Unità di misura default" path="defaultUnitOfMeasureId">
        <n-select
          aria-label="Unità di misura default"
          v-model:value="localDefaultUnitOfMeasureId"
          :options="unitOptions"
          :disabled="isSubmitting"
        />
      </n-form-item>
    </n-form>

    <n-space justify="end" size="small">
      <n-button @click="cancel" :disabled="isSubmitting">Annulla</n-button>
      <n-button type="primary" @click="save" :disabled="!localName.trim()" :loading="isSubmitting">
        {{ isEditMode ? 'Aggiorna' : 'Salva' }}
      </n-button>
    </n-space>
  </n-card>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { NButton, NCard, NForm, NFormItem, NInput, NInputNumber, NSelect, NSpace } from 'naive-ui'
import type { Nutrient } from '@/Interfaces/Nutrients/Nutrient'
import type { UnitOfMeasureDto } from '@/Interfaces/UnitOfMeasureDto'

const props = defineProps<{
  mode?: 'create' | 'edit'
  nutrient?: Nutrient | null
  unitsOfMeasures?: UnitOfMeasureDto[]
  isSubmitting?: boolean
}>()

const emit = defineEmits<{
  save: [payload: { name: string; defaultUnitOfMeasureId?: string | null; positionOrder?: number; defaultQuantity?: number } | Nutrient]
  cancel: []
}>()

const isEditMode = computed(() => props.mode === 'edit')

const localName = ref('')
const localPositionOrder = ref(0)
const localDefaultQuantity = ref(0)
const localDefaultUnitOfMeasureId = ref<string | null>(null)

const unitOptions = computed(() =>
  (props.unitsOfMeasures ?? []).map((u) => ({ label: `${u.name} (${u.abbreviation})`, value: u.id }))
)

const gramsUnitId = computed(() =>
  (props.unitsOfMeasures ?? []).find((u) => u.abbreviation === 'g')?.id ?? null
)

watch(
  () => props.nutrient,
  (n) => {
    localName.value = n?.name ?? ''
    localPositionOrder.value = n?.positionOrder ?? 0
    localDefaultQuantity.value = n?.defaultQuantity ?? 0
    localDefaultUnitOfMeasureId.value = n?.defaultUnitOfMeasureId ?? gramsUnitId.value
  },
  { immediate: true }
)

watch(gramsUnitId, (id) => {
  if (!isEditMode.value && localDefaultUnitOfMeasureId.value === null && id !== null) {
    localDefaultUnitOfMeasureId.value = id
  }
})

function save() {
  if (isEditMode.value && props.nutrient) {
    emit('save', {
      id: props.nutrient.id,
      name: localName.value.trim(),
      positionOrder: localPositionOrder.value,
      defaultQuantity: localDefaultQuantity.value,
      defaultUnitOfMeasureId: localDefaultUnitOfMeasureId.value ?? props.nutrient.defaultUnitOfMeasureId
    } as Nutrient)
  } else {
    emit('save', {
      name: localName.value.trim(),
      positionOrder: localPositionOrder.value,
      defaultQuantity: localDefaultQuantity.value,
      defaultUnitOfMeasureId: localDefaultUnitOfMeasureId.value
    })
  }
}

function cancel() {
  emit('cancel')
}
</script>

<style scoped>
.detail {
  max-width: 640px;
}
</style>
