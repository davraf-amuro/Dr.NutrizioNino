<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import {
  NButton,
  NCard,
  NFormItem,
  NGi,
  NGrid,
  NInputNumber,
  NRadioGroup,
  NRadioButton,
  NSelect,
  NSpace,
  NStep,
  NSteps,
  NTabPane,
  NTabs,
  NTag,
  NText,
  NAlert,
  useMessage
} from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import { macroCssColor } from '@/core/theme/macros'
import { MOBILE_QUERY, useMediaQuery } from '@/core/composables/useMediaQuery'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useTheme } from '@/modules/auth/composables/useTheme'
import { applyMyNutritionalTargetFromCard, getMyNutritionalTarget, setMyNutritionalTarget } from '@/modules/nutritionalTarget/api/nutritionalTarget.api'
import { addProfileEntry, getCurrentProfileEntry, getSciaudoneCard } from '@/modules/userProfile/api/userProfile.api'
import SciaudoneCardPanel from '@/components/UserProfile/SciaudoneCardPanel.vue'
import DeviceTokensPanel from '@/components/UserProfile/DeviceTokensPanel.vue'
import type { NutritionalTargetDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import type { SciaudoneCardDto } from '@/Interfaces/userProfile/SciaudoneCardDto'

const { user } = useAuth()
const isMobile = useMediaQuery(MOBILE_QUERY)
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

// Obiettivo salvato (non il form in modifica): alimenta il tag della fonte e i passi
const savedTarget = ref<NutritionalTargetDto | null>(null)

// ── Tab e passi della pagina ──────────────────────────────────
type ProfileTab = 'nutrition' | 'account'
const activeTab = ref<ProfileTab>('nutrition')

const STEP_MEASUREMENT = 1
const STEP_CARD = 2
const STEP_TARGET = 3

// Primo passo ancora da completare: senza scheda manca la misurazione, senza obiettivo manca l'ultimo passo
const currentStep = computed(() => {
  if (!sciaudoneCard.value) return STEP_MEASUREMENT
  if (!savedTarget.value) return STEP_CARD
  return STEP_TARGET
})
const stepStatus = computed(() => (sciaudoneCard.value && savedTarget.value ? 'finish' : 'process'))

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

// La scheda Sciaudone si calcola sul peso ideale e richiede anche l'altezza (SciaudoneCardService.StageForEntry)
const canComputeCard = computed(() => measurement.idealWeightKg != null && measurement.heightCm != null)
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
  <div class="page">
    <PageHeader title="Profilo" subtitle="Misurazioni, scheda nutrizionale e obiettivo giornaliero." />

    <n-tabs v-model:value="activeTab" type="line" animated class="profile-page">
      <n-tab-pane name="nutrition" tab="Alimentazione">
        <n-space vertical size="large">
          <!-- Catena di dipendenze: la scheda nasce dalla misurazione, l'obiettivo dalla scheda (o a mano) -->
          <n-steps :current="currentStep" :status="stepStatus" size="small" :vertical="isMobile">
            <n-step title="Misurazione" description="Peso ideale e altezza" />
            <n-step title="Scheda Sciaudone" description="Calcolata dall'ultima misurazione" />
            <n-step title="Obiettivo giornaliero" description="Dalla scheda o inserito a mano" />
          </n-steps>

          <n-grid responsive="screen" cols="1 l:3" :x-gap="12" :y-gap="12">
            <n-gi>
              <n-card title="Misurazione" size="large" class="dashboard-card">
                <n-grid :cols="2" :x-gap="12" :y-gap="0">
                  <n-gi>
                    <n-form-item label="Peso attuale" :label-props="{ for: 'peso-attuale' }">
                      <n-input-number v-model:value="measurement.weightKg" :min="0.1" :precision="2" clearable :show-button="false" :input-props="{ id: 'peso-attuale', inputmode: 'decimal' }" class="field">
                        <template #suffix>kg</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item label="Peso ideale" :label-props="{ for: 'peso-ideale' }">
                      <n-input-number v-model:value="measurement.idealWeightKg" :min="0.1" :precision="2" clearable :show-button="false" :input-props="{ id: 'peso-ideale', inputmode: 'decimal' }" class="field">
                        <template #suffix>kg</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item label="Altezza" :label-props="{ for: 'altezza' }">
                      <n-input-number v-model:value="measurement.heightCm" :min="0.1" :precision="2" clearable :show-button="false" :input-props="{ id: 'altezza', inputmode: 'decimal' }" class="field">
                        <template #suffix>cm</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item label="Sesso">
                      <n-select v-model:value="measurement.sex" :options="sexOptions" aria-label="Sesso" clearable class="field" />
                    </n-form-item>
                  </n-gi>
                  <n-gi :span="2">
                    <n-form-item label="Livello di attività">
                      <n-select v-model:value="measurement.job" :options="jobOptions" aria-label="Livello di attività" clearable class="field" />
                    </n-form-item>
                  </n-gi>
                  <n-gi v-if="!canComputeCard" :span="2">
                    <n-alert type="info" :show-icon="true" :bordered="false">
                      Per calcolare la scheda servono peso ideale e altezza: senza, la misurazione si salva ma la scheda non si aggiorna.
                    </n-alert>
                  </n-gi>
                  <n-gi :span="2">
                    <n-button type="primary" block :loading="savingMeasurement" @click="handleSaveMeasurement">Salva misurazione</n-button>
                  </n-gi>
                </n-grid>
              </n-card>
            </n-gi>

            <n-gi>
              <sciaudone-card-panel :card="sciaudoneCard" :applying="applyingCard" @apply="handleApplyCard" />
            </n-gi>

            <n-gi>
              <n-card title="Obiettivo giornaliero" size="large" class="dashboard-card">
                <template #header-extra>
                  <n-tag v-if="savedTarget" size="small" round :bordered="true">Salvato: {{ sourceLabel }}</n-tag>
                </template>
                <p class="target-hint">Valori usati da diario e dashboard. Puoi modificarli a mano o prenderli dalla scheda.</p>
                <n-grid :cols="2" :x-gap="12" :y-gap="0">
                  <n-gi>
                    <n-form-item :label-props="{ for: 'obiettivo-kcal' }">
                      <template #label><span class="macro-label" :style="{ '--macro': macroCssColor('energy') }">Kcal</span></template>
                      <n-input-number v-model:value="target.kcalTarget" :min="0.1" :precision="1" clearable :show-button="false" :input-props="{ id: 'obiettivo-kcal', inputmode: 'decimal' }" class="field">
                        <template #suffix>kcal</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item :label-props="{ for: 'obiettivo-carboidrati' }">
                      <template #label><span class="macro-label" :style="{ '--macro': macroCssColor('carbs') }">Carboidrati</span></template>
                      <n-input-number v-model:value="target.carbsTarget" :min="0.1" :precision="1" clearable :show-button="false" :input-props="{ id: 'obiettivo-carboidrati', inputmode: 'decimal' }" class="field">
                        <template #suffix>g</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item :label-props="{ for: 'obiettivo-proteine' }">
                      <template #label><span class="macro-label" :style="{ '--macro': macroCssColor('protein') }">Proteine</span></template>
                      <n-input-number v-model:value="target.proteinTarget" :min="0.1" :precision="1" clearable :show-button="false" :input-props="{ id: 'obiettivo-proteine', inputmode: 'decimal' }" class="field">
                        <template #suffix>g</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi>
                    <n-form-item :label-props="{ for: 'obiettivo-grassi' }">
                      <template #label><span class="macro-label" :style="{ '--macro': macroCssColor('fat') }">Grassi</span></template>
                      <n-input-number v-model:value="target.fatTarget" :min="0.1" :precision="1" clearable :show-button="false" :input-props="{ id: 'obiettivo-grassi', inputmode: 'decimal' }" class="field">
                        <template #suffix>g</template>
                      </n-input-number>
                    </n-form-item>
                  </n-gi>
                  <n-gi :span="2">
                    <n-button type="primary" block :loading="savingTarget" @click="handleSaveTarget">Salva obiettivo</n-button>
                  </n-gi>
                </n-grid>
              </n-card>
            </n-gi>
          </n-grid>
        </n-space>
      </n-tab-pane>

      <n-tab-pane name="account" tab="Profilo e dispositivi">
        <n-grid responsive="screen" cols="1 m:2" :x-gap="12" :y-gap="12">
          <n-gi>
            <n-card title="Profilo" size="large" class="dashboard-card">
              <n-space vertical size="medium">
                <ErrorState v-if="errorMessage" :message="errorMessage" />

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
      </n-tab-pane>
    </n-tabs>
  </div>
</template>

<style scoped>
.profile-page,
.field {
  width: 100%;
}

.target-hint {
  margin-bottom: var(--nutri-space-4);
  color: var(--c-ink-muted);
  font-size: 13px;
}

.macro-label {
  display: inline-flex;
  align-items: center;
  gap: var(--nutri-space-2);
}

.macro-label::before {
  width: 10px;
  height: 10px;
  border-radius: 3px;
  background: var(--macro);
  content: '';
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
  font-size: 13px;
}

.profile-value {
  font-size: 15px;
}
</style>
