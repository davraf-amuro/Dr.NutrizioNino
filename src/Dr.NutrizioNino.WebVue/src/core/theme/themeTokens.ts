import { ref } from 'vue'

export type ThemeMode = 'light' | 'dark'

// Nome del campo → variabile CSS in assets/styles/tokens.css (unica fonte dei colori)
const TOKEN_VARIABLES = {
  bg: '--c-bg',
  surface: '--c-surface',
  panelLine: '--c-panel-line',
  controlBorder: '--c-control-border',
  ink: '--c-ink',
  inkMuted: '--c-ink-muted',
  federal: '--c-federal',
  onFederal: '--c-on-federal',
  alert: '--c-alert',
  caution: '--c-caution',
  ok: '--c-ok',
  neutral: '--c-neutral',
  panel: '--c-nutri-panel',
  hover: '--c-nutri-hover',
  info: '--c-nutri-info',
  energy: '--c-nutri-energy',
  carbs: '--c-nutri-carbs',
  protein: '--c-nutri-protein',
  fiber: '--c-nutri-fiber',
  fat: '--c-nutri-fat',
  series1: '--c-nutri-series-1',
  series2: '--c-nutri-series-2',
  series3: '--c-nutri-series-3',
  series4: '--c-nutri-series-4',
  series5: '--c-nutri-series-5',
  series6: '--c-nutri-series-6',
  series7: '--c-nutri-series-7',
  series8: '--c-nutri-series-8',
  series9: '--c-nutri-series-9',
  series10: '--c-nutri-series-10'
} as const

export type ThemeTokens = Record<keyof typeof TOKEN_VARIABLES, string>

const readTokens = (): ThemeTokens => {
  const style = getComputedStyle(document.documentElement)
  return Object.fromEntries(
    Object.entries(TOKEN_VARIABLES).map(([key, name]) => [key, style.getPropertyValue(name).trim()])
  ) as ThemeTokens
}

// Valori risolti del tema attivo: servono dove le variabili CSS non arrivano (Naive UI, canvas)
export const themeTokens = ref<ThemeTokens>(readTokens())

export const applyThemeMode = (mode: ThemeMode): void => {
  document.documentElement.dataset.theme = mode
  themeTokens.value = readTokens()
}
