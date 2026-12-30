<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import {
  NButton,
  NCard,
  NCollapse,
  NCollapseItem,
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
  useMessage
} from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import { ALL_BARS } from '@/components/Diary/dayMacros'
import { macroCssColor } from '@/core/theme/macros'
import { MOBILE_QUERY, useMediaQuery } from '@/core/composables/useMediaQuery'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useTheme } from '@/modules/auth/composables/useTheme'
import { applyMyNutritionalTargetFromCard, applyMyNutritionalTargetFromEnergyCard, getMyNutritionalTarget, setMyNutritionalTarget } from '@/modules/nutritionalTarget/api/nutritionalTarget.api'
import { addProfileEntry, getEnergyCard, getProfileHistory, getSciaudoneCard, setEnergyPace } from '@/modules/userProfile/api/userProfile.api'
import { activityLabel } from '@/modules/userProfile/activityLevels'
import ActivityLevelPicker from '@/components/UserProfile/ActivityLevelPicker.vue'
import BirthdateForm from '@/components/UserProfile/BirthdateForm.vue'
import EnergyCardPanel from '@/components/UserProfile/EnergyCardPanel.vue'
import WeightProgressPanel from '@/components/UserProfile/WeightProgressPanel.vue'
import SciaudoneCardPanel from '@/components/UserProfile/SciaudoneCardPanel.vue'
import DeviceTokensPanel from '@/components/UserProfile/DeviceTokensPanel.vue'
import type { NutritionalTargetDto, NutritionalTargetSource, SetNutritionalTargetRequest } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import type { EnergyCardStateDto, EnergyPace } from '@/Interfaces/userProfile/EnergyCardDto'
import type { ProfileEntryDto } from '@/Interfaces/userProfile/ProfileEntryDto'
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
const target = reactive<SetNutritionalTargetRequest>({
  kcalTarget: null,
  carbsTarget: null,
  proteinTarget: null,
  fiberTarget: null,
  fatTarget: null
})
const targetFields = ALL_BARS.map((bar) => ({
  ...bar,
  field: `${bar.key}Target` as const,
  inputId: `obiettivo-${bar.key}`
}))
const savingTarget = ref(false)
const applyingCard = ref(false)

// Obiettivo salvato (non il form in modifica): alimenta il tag della fonte e i passi
const savedTarget = ref<NutritionalTargetDto | null>(null)

// ── Tab e passi della pagina ──────────────────────────────────
const PROFILE_TABS = ['nutrition', 'progress', 'account'] as const
type ProfileTab = (typeof PROFILE_TABS)[number]
const requestedTab = PROFILE_TABS.find((t) => t === useRoute().query.tab)
const activeTab = ref<ProfileTab>(requestedTab ?? 'nutrition')

const STEP_MEASUREMENT = 1
const STEP_CARD = 2
const STEP_TARGET = 3

// Primo passo ancora da completare: senza scheda manca la misurazione, senza obiettivo manca l'ultimo passo
const currentStep = computed(() => {
  if (!energy.value.card) return STEP_MEASUREMENT
  if (!savedTarget.value) return STEP_CARD
  return STEP_TARGET
})
const stepStatus = computed(() => (energy.value.card && savedTarget.value ? 'finish' : 'process'))

const SOURCE_LABELS: Record<NutritionalTargetSource, string> = {
  Manual: 'manuale',
  Card: 'da Sciaudone',
  Energy: 'da scheda'
}
const sourceLabel = computed(() => (savedTarget.value ? SOURCE_LABELS[savedTarget.value.source] : ''))

/** Copia nel form i valori dell'obiettivo salvato. */
const fillTargetForm = (current: NutritionalTargetDto): void => {
  savedTarget.value = current
  target.kcalTarget = current.kcalTarget
  target.carbsTarget = current.carbsTarget
  target.proteinTarget = current.proteinTarget
  target.fiberTarget = current.fiberTarget
  target.fatTarget = current.fatTarget
}

// ── Misurazione e schede ──────────────────────────────────────
const measurement = reactive<{ weightKg: number | null; idealWeightKg: number | null; heightCm: number | null; sex: string | null; job: string | null }>({
  weightKg: null,
  idealWeightKg: null,
  heightCm: null,
  sex: null,
  job: null
})
const savingMeasurement = ref(false)

const sciaudoneCard = ref<SciaudoneCardDto | null>(null)
const energy = ref<EnergyCardStateDto>({ card: null, missing: [] })
const DEFAULT_PACE: EnergyPace = 'standard'
const savingPace = ref(false)
const history = ref<ProfileEntryDto[]>([])

// Livello scelto con le vecchie descrizioni: va riconfermato una volta sola
const levelToConfirm = ref<string | null>(null)

// Senza data di nascita la scheda non nasce: ricordo la misurazione con cui il livello è stato confermato
const CONFIRMED_LEVEL_KEY = 'activity-level-confirmed'
const isLevelConfirmed = (): boolean => {
  const confirmedEntryId = localStorage.getItem(CONFIRMED_LEVEL_KEY)
  return !!energy.value.card || history.value.some((e) => e.id === confirmedEntryId)
}

const sexOptions = [
  { label: 'Uomo', value: 'M' },
  { label: 'Donna', value: 'F' }
]

/** Dati che cambiano dopo ogni misurazione, pesata o data di nascita. */
async function loadCards(): Promise<void> {
  const [energyState, sciaudone, entries, current] = await Promise.all([
    getEnergyCard(),
    getSciaudoneCard(),
    getProfileHistory(),
    getMyNutritionalTarget()
  ])
  energy.value = energyState
  sciaudoneCard.value = sciaudone
  history.value = entries
  if (current) fillTargetForm(current)
}

/** Il form riparte dall'ultima misurazione. */
function fillMeasurementForm(): void {
  const last = history.value[0]
  if (!last) return
  measurement.weightKg = last.weightKg
  measurement.idealWeightKg = last.idealWeightKg
  measurement.heightCm = last.heightCm
  measurement.sex = last.sex
  const confirmed = isLevelConfirmed()
  measurement.job = confirmed ? last.job : null
  levelToConfirm.value = confirmed ? null : activityLabel(history.value.find((e) => e.job)?.job ?? null)
}

const loadError = ref<string | null>(null)

async function loadPage(): Promise<void> {
  loadError.value = null
  try {
    await loadCards()
    fillMeasurementForm()
  } catch {
    loadError.value = 'Errore nel caricamento del profilo'
  }
}

onMounted(loadPage)

/** Nuova data di nascita: ricalcolo con il ritmo attuale, solo se il livello è già stato confermato. */
async function handleBirthdateSaved(): Promise<void> {
  try {
    if (isLevelConfirmed()) await handlePace(energy.value.card?.pace ?? DEFAULT_PACE)
    else energy.value = await getEnergyCard()

    // Con la prima scheda può nascere anche l'obiettivo. Non rileggo il resto: cancellerei le modifiche non salvate nei form
    if (savedTarget.value) return
    const current = await getMyNutritionalTarget()
    if (current) fillTargetForm(current)
  } catch {
    message.error('Errore nel ricalcolo della scheda')
  }
}

async function handlePace(pace: EnergyPace): Promise<void> {
  savingPace.value = true
  try {
    energy.value = await setEnergyPace(pace)
  } catch {
    message.error('Errore nel ricalcolo della scheda')
  } finally {
    savingPace.value = false
  }
}

async function handleApplyEnergyCard(): Promise<void> {
  applyingCard.value = true
  try {
    fillTargetForm(await applyMyNutritionalTargetFromEnergyCard())
    message.success('Obiettivo aggiornato dalla scheda')
  } catch {
    message.error("Errore nell'aggiornamento dell'obiettivo")
  } finally {
    applyingCard.value = false
  }
}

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

/** Copia l'ultima scheda Sciaudone nell'obiettivo giornaliero (valori letti dal server). */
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

/** Salva la misurazione e ricarica le schede, che il backend ricalcola a ogni nuova misurazione. */
async function handleSaveMeasurement(): Promise<void> {
  savingMeasurement.value = true
  try {
    const entry = await addProfileEntry({ ...measurement })
    if (entry.job) localStorage.setItem(CONFIRMED_LEVEL_KEY, entry.id)
    await loadPage()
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
          <ErrorState v-if="loadError" :message="loadError" retryable @retry="loadPage" />
          <!-- Catena di dipendenze: la scheda nasce dalla misurazione, l'obiettivo dalla scheda (o a mano) -->
          <n-steps :current="currentStep" :status="stepStatus" size="small" :vertical="isMobile">
            <n-step title="Misurazione" description="Pesi, altezza e attività" />
            <n-step title="Scheda energetica" description="Calcolata dall'ultima misurazione" />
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
                    <ActivityLevelPicker v-model:value="measurement.job" :previous-label="measurement.job ? null : levelToConfirm" />
                  </n-gi>
                  <n-gi :span="2">
                    <n-button type="primary" block :loading="savingMeasurement" @click="handleSaveMeasurement">Salva misurazione</n-button>
                  </n-gi>
                </n-grid>
              </n-card>
            </n-gi>

            <n-gi>
              <EnergyCardPanel
                :state="energy"
                :target="savedTarget"
                :applying="applyingCard"
                :saving-pace="savingPace"
                @apply="handleApplyEnergyCard"
                @pace="handlePace"
                @birthdate="handleBirthdateSaved"
              />
            </n-gi>

            <n-gi>
              <n-card title="Obiettivo giornaliero" size="large" class="dashboard-card">
                <template #header-extra>
                  <n-tag v-if="savedTarget" size="small" round :bordered="true">Salvato: {{ sourceLabel }}</n-tag>
                </template>
                <p class="target-hint">Valori usati da diario e dashboard. Puoi modificarli a mano o prenderli dalla scheda. Un cambio vale da oggi: i giorni passati restano confrontati con l'obiettivo di allora.</p>
                <n-grid :cols="2" :x-gap="12" :y-gap="0">
                  <n-gi v-for="f in targetFields" :key="f.key" :span="f.key === 'kcal' ? 2 : 1">
                    <n-form-item :label-props="{ for: f.inputId }">
                      <template #label><span class="macro-label" :style="{ '--macro': macroCssColor(f.macro) }">{{ f.label }}</span></template>
                      <n-input-number v-model:value="target[f.field]" :min="0.1" :precision="1" clearable :show-button="false" :input-props="{ id: f.inputId, inputmode: 'decimal' }" class="field">
                        <template #suffix>{{ f.unit }}</template>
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

          <n-collapse>
            <n-collapse-item title="Confronta con la scheda Sciaudone" name="sciaudone">
              <SciaudoneCardPanel :card="sciaudoneCard" :applying="applyingCard" @apply="handleApplyCard" />
            </n-collapse-item>
          </n-collapse>
        </n-space>
      </n-tab-pane>

      <n-tab-pane name="progress" tab="Progressi">
        <ErrorState v-if="loadError" :message="loadError" retryable @retry="loadPage" />
        <WeightProgressPanel v-else :entries="history" :card="energy.card" @saved="loadPage" />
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

                <BirthdateForm @saved="handleBirthdateSaved" />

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
