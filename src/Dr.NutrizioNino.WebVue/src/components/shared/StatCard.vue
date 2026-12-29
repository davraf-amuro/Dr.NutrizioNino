<template>
  <div class="stat-card">
    <span class="stat-card__label">{{ label }}</span>
    <span class="stat-card__value num">
      {{ value }}<small v-if="unit" class="stat-card__unit">{{ unit }}</small>
    </span>
    <span v-if="hint" class="stat-card__hint">{{ hint }}</span>
    <slot />
  </div>
</template>

<script setup lang="ts">
defineProps<{ label: string; value: string | number; unit?: string; hint?: string }>()
</script>

<style scoped>
.stat-card {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-1);
  min-width: 0;
  padding: var(--nutri-space-3);
  border: 1px solid var(--c-panel-line);
  border-radius: var(--nutri-radius-card);
  background: var(--c-surface);
  box-shadow: var(--nutri-shadow);
}

.stat-card__label,
.stat-card__hint {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.stat-card__value {
  font-size: 30px;
  font-weight: 650;
  line-height: 1.2;
}

.stat-card__unit {
  margin-left: var(--nutri-space-1);
  color: var(--c-ink-muted);
  font-size: 14px;
  font-weight: 500;
}
</style>
