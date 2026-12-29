<template>
  <span v-if="isOwner" class="owner-mark" role="img" aria-label="Di tua proprietà" title="Di tua proprietà">
    <AppIcon name="star" :size="16" />
  </span>
  <span v-else class="owner-mark owner-mark--none" role="img" aria-label="Non di tua proprietà">—</span>
</template>

<script setup lang="ts">
import AppIcon from '@/components/shared/AppIcon.vue'

defineProps<{ isOwner: boolean }>()
</script>

<style scoped>
.owner-mark {
  display: inline-flex;
  color: var(--c-federal);
}

.owner-mark--none {
  color: var(--c-ink-muted);
}
</style>
