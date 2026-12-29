<template>
  <n-card :title="isEditMode ? 'Modifica supermercato' : 'Aggiungi nuovo supermercato'" class="detail">
    <n-form ref="formRef" :model="formModel" :rules="rules">
      <n-form-item label="Nome" path="name" :label-props="{ for: 'supermarket-name' }">
        <n-input :input-props="{ id: 'supermarket-name' }"
          v-model:value="formModel.name"
          placeholder="Inserisci il nome del supermercato"
          clearable
          :disabled="isSubmitting"
        />
      </n-form-item>
    </n-form>

    <n-space justify="end" size="small">
      <n-button @click="cancel" :disabled="isSubmitting">Annulla</n-button>
      <n-button type="primary" @click="save" :loading="isSubmitting">
        {{ isEditMode ? 'Aggiorna' : 'Salva' }}
      </n-button>
    </n-space>
  </n-card>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue'
import { NButton, NCard, NForm, NFormItem, NInput, NSpace, type FormInst, type FormRules } from 'naive-ui'
import type { Supermarket } from '@/Interfaces/Supermarket'

const props = defineProps<{
  mode?: 'create' | 'edit'
  supermarket?: Supermarket | null
  isSubmitting?: boolean
}>()

const emit = defineEmits<{
  save: [name: string]
  cancel: []
}>()

const formRef = ref<FormInst | null>(null)
const formModel = reactive({ name: '' })
const isEditMode = computed(() => props.mode === 'edit')

const rules: FormRules = {
  name: [{ required: true, message: 'Il nome è obbligatorio', trigger: ['blur', 'input'] }]
}

watch(
  () => props.supermarket,
  (supermarket) => {
    formModel.name = supermarket?.name ?? ''
  },
  { immediate: true }
)

function save() {
  formRef.value?.validate((errors) => {
    if (!errors) {
      emit('save', formModel.name.trim())
      formModel.name = ''
    }
  })
}

function cancel() {
  emit('cancel')
  formModel.name = ''
}
</script>

<style scoped>
.detail {
  max-width: 640px;
}
</style>
