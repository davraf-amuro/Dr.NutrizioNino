<template>
  <n-alert type="error" :show-icon="true" :bordered="false" role="alert">
    {{ message }}
    <div v-if="retryable" class="error-state__action">
      <n-button size="small" @click="emit('retry')">Riprova</n-button>
    </div>
  </n-alert>
</template>

<script setup lang="ts">
import { NAlert, NButton } from 'naive-ui'

defineProps<{ message: string; retryable?: boolean }>()
const emit = defineEmits<{ retry: [] }>()
</script>

<style scoped>
.error-state__action {
  margin-top: var(--nutri-space-2);
}
</style>
