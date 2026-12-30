<template>
  <div class="birthdate">
    <label :for="inputId">Data di nascita</label>
    <div class="birthdate__row">
      <input
        :id="inputId"
        v-model="draft"
        type="date"
        class="birthdate__input"
        autocomplete="bday"
        :max="todayKey()"
        :aria-describedby="`${inputId}-aiuto`"
      />
      <n-button type="primary" :loading="saving" :disabled="!draft" @click="save">Salva</n-button>
    </div>
    <span :id="`${inputId}-aiuto`" class="birthdate__hint">Serve a calcolare l'età nella scheda energetica.</span>
    <ErrorState v-if="errorMessage" :message="errorMessage" />
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, useId } from 'vue'
import { NButton, useMessage } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import { ApiError } from '@/core/http/ApiError'
import { todayKey } from '@/core/utils/dayKey'
import { authApi } from '@/modules/auth/api/auth.api'

// Valore del server per una data mai inserita
const EMPTY_DATE = '0001-01-01'
const BAD_REQUEST = 400

const emit = defineEmits<{ saved: [] }>()

const message = useMessage()
const inputId = `data-nascita-${useId()}`
const draft = ref('')
const saving = ref(false)
const errorMessage = ref<string | null>(null)

onMounted(async () => {
  try {
    const { dateOfBirth } = await authApi.me()
    draft.value = dateOfBirth === EMPTY_DATE ? '' : dateOfBirth
  } catch {
    errorMessage.value = 'Errore nel caricamento della data di nascita'
  }
})

async function save(): Promise<void> {
  saving.value = true
  errorMessage.value = null
  try {
    await authApi.updateBirthdate(draft.value)
    message.success('Data di nascita aggiornata')
    emit('saved')
  } catch (error) {
    errorMessage.value =
      error instanceof ApiError && error.status === BAD_REQUEST
        ? "Data non valida: l'età deve essere compresa tra 18 e 100 anni."
        : 'Errore nel salvataggio della data di nascita'
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.birthdate {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.birthdate__row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nutri-space-2);
}

.birthdate__input {
  min-height: 34px;
  padding: 0 var(--nutri-space-3);
  border: 1px solid var(--c-control-border);
  border-radius: 8px;
  background: var(--c-surface);
  color: var(--c-ink);
  color-scheme: inherit;
  font: inherit;
}

.birthdate__hint {
  color: var(--c-ink-muted);
  font-size: 13px;
}
</style>
