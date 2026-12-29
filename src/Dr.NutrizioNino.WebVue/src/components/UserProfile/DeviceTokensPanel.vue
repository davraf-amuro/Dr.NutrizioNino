<template>
  <n-card title="Dispositivi" size="large">
    <n-space vertical size="medium">
      <n-text depth="3">
        I dispositivi con l'app Android possono sincronizzarsi con il tuo account. Il token si mostra una sola
        volta: copialo nelle impostazioni dell'app.
      </n-text>

      <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
        {{ errorMessage }}
      </n-alert>

      <n-alert v-if="created" type="warning" title="Token generato" :show-icon="true" :bordered="false">
        <n-space vertical size="small">
          <n-text>
            Dispositivo <strong>{{ created.name }}</strong>. Copialo ora: non sarà più visibile.
          </n-text>
          <n-input :value="created.token" readonly type="text" :input-props="{ 'aria-label': 'Token del dispositivo' }" />
          <n-space>
            <n-button type="primary" size="small" @click="copyToken">Copia token</n-button>
            <n-button size="small" @click="created = null">Ho copiato il token</n-button>
          </n-space>
        </n-space>
      </n-alert>

      <n-space v-if="devices.length" vertical size="small">
        <div v-for="device in devices" :key="device.id" class="device-row">
          <div class="device-info">
            <n-text class="device-name">{{ device.name }}</n-text>
            <n-text depth="3" class="device-meta">{{ describe(device) }}</n-text>
          </div>
          <n-tag v-if="device.revokedAt" size="small" :bordered="false">Revocato</n-tag>
          <n-popconfirm v-else @positive-click="handleRevoke(device.id)">
            <template #trigger>
              <n-button size="small" :disabled="isLoading">Revoca</n-button>
            </template>
            Il dispositivo non potrà più sincronizzare. Revocare?
          </n-popconfirm>
        </div>
      </n-space>
      <n-text v-else depth="3">Nessun dispositivo collegato.</n-text>

      <n-form-item label="Nome del nuovo dispositivo" :label-props="{ for: 'device-name' }" :show-feedback="false">
        <n-input-group>
          <n-input
            v-model:value="newName"
            :input-props="{ id: 'device-name' }"
            :maxlength="deviceNameMaxLength"
            placeholder="Es. Pixel di Davide"
            @keyup.enter="handleAdd"
          />
          <n-button type="primary" :loading="isLoading" :disabled="!newName.trim()" @click="handleAdd">
            Aggiungi dispositivo
          </n-button>
        </n-input-group>
      </n-form-item>
    </n-space>
  </n-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import {
  NAlert,
  NButton,
  NCard,
  NFormItem,
  NInput,
  NInputGroup,
  NPopconfirm,
  NSpace,
  NTag,
  NText,
  useMessage
} from 'naive-ui'
import type { DeviceTokenCreatedDto, DeviceTokenDto } from '@/Interfaces/deviceTokens/DeviceTokenDto'
import { useDeviceTokens } from '@/modules/deviceTokens/composables/useDeviceTokens'

// Limite del backend (SyncLimits.DeviceNameMaxLength)
const deviceNameMaxLength = 50

const message = useMessage()
const { devices, isLoading, errorMessage, load, add, revoke } = useDeviceTokens()

const newName = ref('')
const created = ref<DeviceTokenCreatedDto | null>(null)

onMounted(load)

const formatDate = (iso: string): string =>
  new Date(iso).toLocaleString('it-IT', { dateStyle: 'short', timeStyle: 'short' })

/** Riga di dettaglio: aggiunto il, ultima sincronizzazione. */
const describe = (device: DeviceTokenDto): string => {
  const added = `Aggiunto il ${formatDate(device.createdAt)}`
  if (device.revokedAt) return `${added} · revocato il ${formatDate(device.revokedAt)}`
  return device.lastUsedAt
    ? `${added} · ultimo uso ${formatDate(device.lastUsedAt)}`
    : `${added} · mai usato`
}

async function handleAdd(): Promise<void> {
  if (!newName.value.trim() || isLoading.value) return
  const result = await add(newName.value)
  if (result) {
    created.value = result
    newName.value = ''
  }
}

async function handleRevoke(id: string): Promise<void> {
  if (await revoke(id)) message.success('Dispositivo revocato')
}

async function copyToken(): Promise<void> {
  if (!created.value) return
  try {
    await navigator.clipboard.writeText(created.value.token)
    message.success('Token copiato')
  } catch {
    // Clipboard non disponibile (es. HTTP in LAN): il token resta selezionabile nel campo
    message.warning('Copia non riuscita: selezionalo e copialo a mano')
  }
}
</script>

<style scoped>
.device-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-block: var(--nutri-space-2);
  border-bottom: 1px solid var(--c-panel-line);
}

.device-info {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.device-name {
  font-size: 15px;
}

.device-meta {
  font-size: 12px;
}
</style>
