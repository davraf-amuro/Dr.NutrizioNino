<template>
  <div class="empty-state">
    <AppIcon :name="icon" :size="32" />
    <p class="empty-state__title">{{ title }}</p>
    <p v-if="description" class="empty-state__text">{{ description }}</p>
    <slot />
  </div>
</template>

<script setup lang="ts">
import AppIcon from '@/components/shared/AppIcon.vue'
import type { IconName } from '@/components/shared/iconPaths'

withDefaults(defineProps<{ title: string; description?: string; icon?: IconName }>(), {
  description: undefined,
  icon: 'empty'
})
</script>

<style scoped>
.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--nutri-space-2);
  padding: var(--nutri-space-6) var(--nutri-space-4);
  color: var(--c-ink-muted);
  text-align: center;
}

.empty-state__title {
  color: var(--c-ink);
  font-weight: 600;
}

.empty-state__text {
  max-width: 48ch;
  font-size: 14px;
}
</style>
