<script setup lang="ts">
import { watch } from 'vue'
import { RouterView, useRoute } from 'vue-router'
import {
  NConfigProvider,
  NDialogProvider,
  NMessageProvider,
  NNotificationProvider,
  createLocale,
  dateItIT,
  itIT
} from 'naive-ui'
import AppLayout from '@/components/layout/AppLayout.vue'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useOpenIssueCounts } from '@/modules/foodIssues/composables/useOpenIssueCounts'
import { useTheme } from '@/modules/auth/composables/useTheme'

// Segnaposto di default corti: quelli della libreria non stanno nei campi stretti
const locale = createLocale(
  {
    Input: { placeholder: 'Inserisci' },
    InputNumber: { placeholder: 'Inserisci' },
    Select: { placeholder: 'Seleziona' }
  },
  itIT
)

const route = useRoute()
const { isAdmin } = useAuth()
const { resolvedTheme, themeOverrides } = useTheme()
const { loadOpenCounts } = useOpenIssueCounts()

// Contatore dei problemi aperti nel menu, solo per l'admin; ricaricato a ogni cambio pagina
watch(
  () => [isAdmin.value, route.path] as const,
  ([admin]) => {
    if (admin) void loadOpenCounts()
  },
  { immediate: true }
)
</script>

<template>
  <n-config-provider
    :theme="resolvedTheme"
    :theme-overrides="themeOverrides"
    :locale="locale"
    :date-locale="dateItIT"
  >
    <n-notification-provider>
      <n-message-provider>
        <n-dialog-provider>
          <AppLayout>
            <RouterView />
          </AppLayout>
        </n-dialog-provider>
      </n-message-provider>
    </n-notification-provider>
  </n-config-provider>
</template>
