import { computed } from 'vue'
import { Chart } from 'chart.js'
import { themeTokens } from '@/core/theme/themeTokens'

// Le regole CSS sul movimento ridotto non raggiungono il canvas
if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) Chart.defaults.animation = false

/** Colori dei grafici presi dal tema attivo: vanno letti dentro un computed per seguirne i cambi. */
export const seriesColors = computed(() => {
  const t = themeTokens.value
  return [
    t.series1, t.series2, t.series3, t.series4, t.series5,
    t.series6, t.series7, t.series8, t.series9, t.series10
  ]
})

// Palette ciclica per serie senza semantica (es. pasti): non riusa mai i colori dei macro
export const seriesColor = (index: number): string =>
  seriesColors.value[index % seriesColors.value.length]

/** Assi, griglia e legenda comuni a tutti i grafici. */
export const chartAxisColors = computed(() => ({
  text: themeTokens.value.inkMuted,
  grid: themeTokens.value.panelLine,
  target: themeTokens.value.ink
}))
