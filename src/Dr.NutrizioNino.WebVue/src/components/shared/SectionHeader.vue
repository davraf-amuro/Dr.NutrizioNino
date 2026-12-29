<template>
  <div class="section-header">
    <div>
      <h2 class="section-header__title">{{ title }}</h2>
      <p v-if="subtitle" class="section-header__subtitle">{{ subtitle }}</p>
    </div>
    <slot name="actions" />
  </div>
</template>

<script setup lang="ts">
defineProps<{ title: string; subtitle?: string }>()
</script>

<style scoped>
.section-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--nutri-space-3);
}

.section-header__title {
  font-size: 17px;
  font-weight: 600;
  line-height: 1.35;
}

.section-header__subtitle {
  color: var(--c-ink-muted);
  font-size: 13px;
}
</style>
