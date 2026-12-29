<template>
  <svg
    class="app-icon"
    :width="size"
    :height="size"
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    stroke-width="1.8"
    stroke-linecap="round"
    stroke-linejoin="round"
    aria-hidden="true"
    focusable="false"
  >
    <path :d="ICON_PATHS[name]" />
  </svg>
</template>

<script setup lang="ts">
import { ICON_PATHS, type IconName } from '@/components/shared/iconPaths'

// Sempre decorativa: il nome accessibile sta sul controllo o sul testo accanto
withDefaults(defineProps<{ name: IconName; size?: number }>(), { size: 20 })
</script>

<style scoped>
.app-icon {
  display: block;
  flex-shrink: 0;
}
</style>
