import { computed, ref, watch } from 'vue'
import { darkTheme, lightTheme, useOsTheme } from 'naive-ui'
import { authApi } from '@/modules/auth/api/auth.api'
import { buildNaiveOverrides } from '@/core/theme/naiveOverrides'
import { applyThemeMode, themeTokens, type ThemeMode } from '@/core/theme/themeTokens'

const STORAGE_KEY = 'theme'
const osTheme = useOsTheme()

function readStorage(): string {
  return localStorage.getItem(STORAGE_KEY) ?? 'system'
}

const preference = ref<string>(readStorage())

const mode = computed<ThemeMode>(() => {
  if (preference.value === 'dark' || preference.value === 'light') return preference.value
  // system
  return osTheme.value === 'dark' ? 'dark' : 'light'
})

// Sincrono: data-theme e i token letti dal CSS devono cambiare insieme al tema di Naive UI
watch(mode, applyThemeMode, { immediate: true, flush: 'sync' })

const themeOverrides = computed(() => buildNaiveOverrides(themeTokens.value))

export function useTheme() {
  const resolvedTheme = computed(() => (mode.value === 'dark' ? darkTheme : lightTheme))

  function applyPreference(value: string): void {
    preference.value = value
    localStorage.setItem(STORAGE_KEY, value)
  }

  async function setTheme(value: string): Promise<void> {
    applyPreference(value)
    await authApi.updateTheme(value)
  }

  function initFromUser(themePreference: string): void {
    applyPreference(themePreference)
  }

  return { preference, resolvedTheme, themeOverrides, setTheme, initFromUser }
}
