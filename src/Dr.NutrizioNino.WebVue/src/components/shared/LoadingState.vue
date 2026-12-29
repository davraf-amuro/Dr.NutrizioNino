<template>
  <div class="loading-state" role="status">
    <n-spin size="small" />
    <span>{{ label }}</span>
  </div>
</template>

<script setup lang="ts">
import { NSpin } from 'naive-ui'

withDefaults(defineProps<{ label?: string }>(), { label: 'Caricamento in corso…' })
</script>

<style scoped>
.loading-state {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--nutri-space-3);
  padding: var(--nutri-space-5);
  color: var(--c-ink-muted);
}
</style>
