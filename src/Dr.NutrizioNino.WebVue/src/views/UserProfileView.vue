<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { NButton, NCard, NFormItem, NGi, NGrid, NInputNumber, NRadioGroup, NRadioButton, NSelect, NSpace, NTag, NText, NAlert, useMessage } from 'naive-ui'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useTheme } from '@/modules/auth/composables/useTheme'
import { applyMyNutritionalTargetFromCard, getMyNutritionalTarget, setMyNutritionalTarget } from '@/modules/nutritionalTarget/api/nutritionalTarget.api'
import { addProfileEntry, getCurrentProfileEntry, getSciaudoneCard } from '@/modules/userProfile/api/userProfile.api'
import SciaudoneCardPanel from '@/components/UserProfile/SciaudoneCardPanel.vue'
import DeviceTokensPanel from '@/components/UserProfile/DeviceTokensPanel.vue'
import TodayMacrosPanel from '@/components/UserProfile/TodayMacrosPanel.vue'
import type { DiaryTargetDto } from '@/Interfaces/diary/DiaryDto'
import type { NutritionalTargetDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import type { SciaudoneCardDto } from '@/Interfaces/userProfile/SciaudoneCardDto'

const { user } = useAuth()
const { preference, setTheme } = useTheme()
const message = useMessage()

const saving = ref(false)
const errorMessage = ref<string | null>(null)

const themeOptions = [
  { label: 'Chiaro', value: 'light' },
  { label: 'Scuro', value: 'dark' },
  { label: 'Sistema', value: 'system' }
]

async function handleThemeChange(value: string): Promise<void> {
  saving.value = true
  errorMessage.value = null
  try {
    await setTheme(value)
    message.success('Tema aggiornato')
  } catch {
    errorMessage.value = 'Errore nel salvataggio del tema'
  } finally {
    saving.value = false
  }
}

// ── Obiettivo giornaliero ─────────────────────────────────────
const target = reactive<{ kcalTarget: number | null; carbsTarget: number | null; proteinTarget: number | null; fatTarget: number | null }>({
  kcalTarget: null,
  carbsTarget: null,
  proteinTarget: null,
  fatTarget: null
})
const savingTarget = ref(false)
const applyingCard = ref(false)

// Obiettivo salvato (non il form in modifica): alimenta la card «Oggi» e il tag della fonte
const savedTarget = ref<NutritionalTargetDto | null>(null)

const savedTargetForToday = computed<DiaryTargetDto | null>(() =>
  savedTarget.value
    ? {
        kcal: savedTarget.value.kcalTarget,
        carbs: savedTarget.value.carbsTarget,
        protein: savedTarget.value.proteinTarget,
        fat: savedTarget.value.fatTarget
      }
    : null
)

const sourceLabel = computed(() => (savedTarget.value?.source === 'Card' ? 'da scheda' : 'manuale'))

/** Copia nel form i valori dell'obiettivo salvato. */
const fillTargetForm = (current: NutritionalTargetDto): void => {
  savedTarget.value = current
  target.kcalTarget = current.kcalTarget
  target.carbsTarget = current.carbsTarget
  target.proteinTarget = current.proteinTarget
  target.fatTarget = current.fatTarget
}

// ── Misurazione e scheda Sciaudone ────────────────────────────
const measurement = reactive<{ weightKg: number | null; idealWeightKg: number | null; heightCm: number | null; sex: string | null; job: string | null }>({
  weightKg: null,
  idealWeightKg: null,
  heightCm: null,
  sex: null,
  job: null
})
const savingMeasurement = ref(false)
const sciaudoneCard = ref<SciaudoneCardDto | null>(null)

const sexOptions = [
  { label: 'Uomo', value: 'M' },
  { label: 'Donna', value: 'F' }
]

const jobOptions = [
  { label: 'Sedentario', value: 'sedentario' },
  { label: 'Moderato', value: 'moderato' },
  { label: 'Attivo', value: 'attivo' },
  { label: 'Molto attivo', value: 'molto_attivo' }
]

onMounted(async () => {
  const current = await getMyNutritionalTarget()
  if (current) {
    fillTargetForm(current)
  }

  // Precarico l'ultima misurazione così il form parte dai valori noti
  const lastEntry = await getCurrentProfileEntry()
  if (lastEntry) {
    measurement.weightKg = lastEntry.weightKg
    measurement.idealWeightKg = lastEntry.idealWeightKg
    measurement.heightCm = lastEntry.heightCm
    measurement.sex = lastEntry.sex
    measurement.job = lastEntry.job
  }

  sciaudoneCard.value = await getSciaudoneCard()
})

async function handleSaveTarget(): Promise<void> {
  savingTarget.value = true
  try {
    fillTargetForm(await setMyNutritionalTarget({ ...target }))
    message.success('Obiettivo aggiornato')
  } catch {
    message.error("Errore nel salvataggio dell'obiettivo")
  } finally {
    savingTarget.value = false
  }
}

/** Copia l'ultima scheda nell'obiettivo giornaliero (valori letti dal server). */
async function handleApplyCard(): Promise<void> {
  applyingCard.value = true
  try {
    const updated = await applyMyNutritionalTargetFromCard()
    if (updated) {
      fillTargetForm(updated)
      message.success('Obiettivo aggiornato dalla scheda')
    } else {
      message.warning('Nessuna scheda disponibile')
    }
  } catch {
    message.error("Errore nell'aggiornamento dell'obiettivo")
  } finally {
    applyingCard.value = false
  }
}

/** Salva la misurazione e ricarica la scheda, che il backend ricalcola a ogni nuova misurazione. */
async function handleSaveMeasurement(): Promise<void> {
  savingMeasurement.value = true
  try {
    await addProfileEntry({ ...measurement })
    sciaudoneCard.value = await getSciaudoneCard()
    // La prima scheda crea l'obiettivo se mancava: lo ricarico
    const current = await getMyNutritionalTarget()
    if (current) {
      fillTargetForm(current)
    }
    message.success('Misurazione registrata')
  } catch {
    message.error('Errore nel salvataggio della misurazione')
  } finally {
    savingMeasurement.value = false
  }
}
</script>

<template>
  <!-- Dashboard: 1 colonna su mobile, 2 da tablet, 3 da desktop -->
  <n-grid class="profile-page" responsive="screen" cols="1 m:2 l:3" :x-gap="16" :y-gap="16">
    <n-gi>
      <today-macros-panel :target="savedTargetForToday" />
    </n-gi>

    <n-gi>
      <n-card title="Obiettivo giornaliero" size="large" class="dashboard-card">
        <template #header-extra>
          <n-tag v-if="savedTarget" size="small" round :bordered="true">{{ sourceLabel }}</n-tag>
        </template>
        <n-grid :cols="2" :x-gap="12" :y-gap="8">
          <n-gi>
            <n-form-item label="Kcal">
              <n-input-number v-model:value="target.kcalTarget" :min="0.1" :precision="1" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Carboidrati (g)">
              <n-input-number v-model:value="target.carbsTarget" :min="0.1" :precision="1" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Proteine (g)">
              <n-input-number v-model:value="target.proteinTarget" :min="0.1" :precision="1" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Grassi (g)">
              <n-input-number v-model:value="target.fatTarget" :min="0.1" :precision="1" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi :span="2">
            <n-button type="primary" :loading="savingTarget" @click="handleSaveTarget">Salva obiettivo</n-button>
          </n-gi>
        </n-grid>
      </n-card>
    </n-gi>

    <n-gi>
      <sciaudone-card-panel :card="sciaudoneCard" :applying="applyingCard" @apply="handleApplyCard" />
    </n-gi>

    <n-gi>
      <n-card title="Misurazione" size="large" class="dashboard-card">
        <n-grid :cols="2" :x-gap="12" :y-gap="8">
          <n-gi>
            <n-form-item label="Peso attuale (kg)">
              <n-input-number v-model:value="measurement.weightKg" :min="0.1" :precision="2" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Peso ideale (kg)">
              <n-input-number v-model:value="measurement.idealWeightKg" :min="0.1" :precision="2" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Altezza (cm)">
              <n-input-number v-model:value="measurement.heightCm" :min="0.1" :precision="2" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi>
            <n-form-item label="Sesso">
              <n-select v-model:value="measurement.sex" :options="sexOptions" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi :span="2">
            <n-form-item label="Livello di attività">
              <n-select v-model:value="measurement.job" :options="jobOptions" clearable style="width: 100%" />
            </n-form-item>
          </n-gi>
          <n-gi :span="2">
            <n-button type="primary" :loading="savingMeasurement" @click="handleSaveMeasurement">Salva misurazione</n-button>
          </n-gi>
        </n-grid>
      </n-card>
    </n-gi>

    <n-gi>
      <n-card title="Profilo" size="large" class="dashboard-card">
        <n-space vertical size="medium">
          <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
            {{ errorMessage }}
          </n-alert>

          <div v-if="user" class="profile-info">
            <n-text depth="3" class="profile-label">Utente</n-text>
            <n-text class="profile-value">{{ user.userName }}</n-text>
          </div>

          <div class="profile-info">
            <n-text depth="3" class="profile-label">Tema interfaccia</n-text>
            <n-radio-group
              :value="preference"
              :disabled="saving"
              @update:value="handleThemeChange"
            >
              <n-radio-button
                v-for="opt in themeOptions"
                :key="opt.value"
                :value="opt.value"
                :label="opt.label"
              />
            </n-radio-group>
          </div>
        </n-space>
      </n-card>
    </n-gi>

    <n-gi>
      <device-tokens-panel />
    </n-gi>
  </n-grid>
</template>

<style scoped>
.profile-page {
  width: 100%;
}

/* Card della stessa riga alte uguali */
.dashboard-card {
  height: 100%;
}

.profile-info {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.profile-label {
  font-size: 12px;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.profile-value {
  font-size: 15px;
}
</style>
