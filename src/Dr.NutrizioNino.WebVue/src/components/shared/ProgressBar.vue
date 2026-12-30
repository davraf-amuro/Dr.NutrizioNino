<template>
  <div class="progress-bar" :style="{ height: `${height}px` }" aria-hidden="true">
    <span class="progress-bar__fill" :style="{ width: `${position(percent)}%`, background: color }" />
    <span v-if="band" class="progress-bar__band" :style="bandStyle" />
    <span v-for="m in marks" :key="m" class="progress-bar__mark" :style="{ left: `${position(m)}%` }" />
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
    /** Valore (in %) a cui la barra è piena. */
    scaleMax?: number
    /** Fascia corretta, stessa unità di percent; end assente = nessun massimo. */
    band?: { start: number; end?: number }
  }>(),
  { color: 'var(--c-federal)', height: 8, scaleMax: FULL_PERCENT, band: undefined }
)

/** Posizione sulla barra, tagliata ai bordi. */
const position = (value: number): number =>
  Math.max(0, Math.min((value / props.scaleMax) * FULL_PERCENT, FULL_PERCENT))

const bandStyle = computed(() => {
  if (!props.band) return undefined
  const start = position(props.band.start)
  const end = position(props.band.end ?? props.scaleMax)
  return { left: `${start}%`, width: `${end - start}%` }
})

// Una tacca per estremo; un massimo oltre la scala non ha tacca
const marks = computed(() =>
  [props.band?.start, props.band?.end].filter(
    (m): m is number => m !== undefined && m < props.scaleMax
  )
)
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
  inset-block: 0;
  background: var(--c-ink);
  opacity: 0.18;
}

/* Bordo del colore di fondo: la tacca resta leggibile anche sopra il riempimento */
.progress-bar__mark {
  position: absolute;
  inset-block: 0;
  width: 2px;
  margin-left: -1px;
  background: var(--c-ink);
  box-shadow: 0 0 0 1px var(--c-surface);
}
</style>
