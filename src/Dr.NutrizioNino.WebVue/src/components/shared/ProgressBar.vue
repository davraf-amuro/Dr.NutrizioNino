<template>
  <div class="progress-bar" :style="{ height: `${height}px` }" aria-hidden="true">
    <span class="progress-bar__fill" :style="{ width: `${filled}%`, background: color }" />
    <span
      v-if="bandStart !== undefined"
      class="progress-bar__band"
      :style="{ left: `${bandStart}%` }"
      :title="bandTitle"
    />
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'

const FULL_PERCENT = 100

// Barra solo visiva: valori, ruolo e testo accessibile li fornisce il componente che la usa
const props = withDefaults(
  defineProps<{
    percent: number
    color?: string
    height?: number
    /** Inizio (in %) della fascia obiettivo, che arriva fino al fondo della barra. */
    bandStart?: number
    bandTitle?: string
  }>(),
  { color: 'var(--c-federal)', height: 8, bandStart: undefined, bandTitle: undefined }
)

const filled = computed(() => Math.max(0, Math.min(props.percent, FULL_PERCENT)))
</script>

<style scoped>
.progress-bar {
  position: relative;
  overflow: hidden;
  border-radius: 999px;
  background: var(--c-panel-line);
}

.progress-bar__fill {
  display: block;
  height: 100%;
  border-radius: inherit;
  transition: width var(--nutri-transition);
}

.progress-bar__band {
  position: absolute;
  inset: 0 0 0 auto;
  border-left: 2px solid var(--c-ink);
  background: var(--c-ink);
  opacity: 0.3;
}
</style>
