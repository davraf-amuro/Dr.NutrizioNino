<template>
  <n-card title="Scheda energetica" size="large" class="energy">
    <div class="energy__body">
      <template v-if="card">
        <p class="energy__meta">
          Calcolata il {{ parseUtc(card.computedAt).toLocaleDateString('it-IT') }}: {{ formatKg(card.weightKg) }}, obiettivo
          {{ formatKg(card.idealWeightKg) }}, {{ card.ageYears }} anni, attività «{{ activityLabel(card.activityCode) }}».
        </p>

        <dl class="energy__values">
          <div
            v-for="v in values"
            :key="v.label"
            class="energy__value"
            :class="{ 'energy__value--main': v.macro === 'energy' }"
            :style="{ borderLeftColor: macroCssColor(v.macro) }"
          >
            <dt>{{ v.label }}</dt>
            <dd class="num">{{ v.amount }} <small>{{ v.unit }}</small></dd>
          </div>
        </dl>

        <p class="energy__meta num">{{ expenditureText }}</p>

        <!-- Senza deficit il ritmo non cambia nulla -->
        <div v-if="card.deficitPct">
          <span id="ritmo-label">Ritmo</span>
          <n-radio-group
            :value="card.pace"
            :disabled="savingPace || missing.length > 0"
            aria-labelledby="ritmo-label"
            class="energy__pace"
            @update:value="emit('pace', $event)"
          >
            <n-radio-button v-for="p in PACES" :key="p.value" :value="p.value">{{ p.label }}</n-radio-button>
          </n-radio-group>
        </div>

        <n-alert v-if="card.forecast" type="info" :show-icon="true" :bordered="false" title="Verso il peso ideale">
          Indicativamente {{ forecastText(card.forecast) }}, se le calorie restano vicine all'obiettivo.
        </n-alert>

        <n-alert v-for="w in card.warnings" :key="w" type="warning" :show-icon="true" :bordered="false">
          {{ WARNING_TEXTS[w] }}
        </n-alert>

        <n-alert v-if="proposal" type="info" :show-icon="true" :bordered="false">
          Con i dati aggiornati l'obiettivo sarebbe {{ Math.round(card.kcal) }} kcal (ora {{ Math.round(targetKcal ?? 0) }}).
          <div class="energy__actions">
            <n-button size="small" type="primary" :loading="applying" @click="emit('apply')">Aggiorna</n-button>
            <n-button size="small" @click="keepTarget">Mantieni</n-button>
          </div>
        </n-alert>

        <n-button v-else type="primary" block :loading="applying" @click="emit('apply')">
          <template #icon><AppIcon name="target" :size="18" /></template>
          Usa la scheda come obiettivo
        </n-button>
      </template>

      <EmptyState
        v-else
        icon="target"
        title="Scheda non ancora calcolata"
        :description="missing.length ? 'Mancano alcuni dati.' : 'Conferma il livello di attività e salva la misurazione.'"
      />

      <n-alert v-if="missingTexts.length" type="info" :show-icon="true" :bordered="false" title="Per calcolare la scheda serve ancora">
        <ul class="energy__missing">
          <li v-for="text in missingTexts" :key="text">{{ text }}</li>
        </ul>
      </n-alert>

      <BirthdateForm v-if="needsBirthdate" @saved="emit('birthdate')" />

      <p class="energy__meta">Stima generica calcolata con formule standard: non sostituisce una consulenza nutrizionale.</p>
    </div>
  </n-card>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { NAlert, NButton, NCard, NRadioButton, NRadioGroup } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'
import EmptyState from '@/components/shared/EmptyState.vue'
import BirthdateForm from '@/components/UserProfile/BirthdateForm.vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
import type {
  EnergyCardMissing,
  EnergyCardStateDto,
  EnergyCardWarning,
  EnergyPace
} from '@/Interfaces/userProfile/EnergyCardDto'
import type { NutritionalTargetDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import { activityLabel } from '@/modules/userProfile/activityLevels'
import { forecastText, formatGrams, formatKg, parseUtc } from '@/modules/userProfile/weightTrend'

// Sotto questo scarto non vale la pena proporre un cambio di obiettivo
const PROPOSAL_MIN_KCAL = 50
const DISMISSED_KEY = 'energy-card-kept'

const PACES: { value: EnergyPace; label: string }[] = [
  { value: 'slow', label: 'Lento −10%' },
  { value: 'standard', label: 'Standard −20%' },
  { value: 'fast', label: 'Rapido −25%' }
]

const WARNING_TEXTS: Record<EnergyCardWarning, string> = {
  KcalBelowMinimum: 'Le calorie della scheda sono sotto le 1200: conviene confrontarsi con un professionista.',
  IdealWeightUnderweight:
    'Il peso ideale indicato è sotto la fascia di riferimento per la tua altezza (BMI 18,5): la scheda non applica un deficit.'
}

const MISSING_TEXTS: Record<EnergyCardMissing, string> = {
  Measurement: 'una misurazione completa',
  WeightKg: 'il peso attuale',
  IdealWeightKg: 'il peso ideale',
  HeightCm: "l'altezza",
  Sex: 'il sesso',
  Activity: 'il livello di attività',
  BirthDate: 'la data di nascita',
  AgeNotSupported: "un'età tra 18 e 100 anni: la formula vale solo per adulti"
}

const props = defineProps<{
  state: EnergyCardStateDto
  target: NutritionalTargetDto | null
  applying?: boolean
  savingPace?: boolean
}>()

const emit = defineEmits<{ apply: []; pace: [pace: EnergyPace]; birthdate: [] }>()

const card = computed(() => props.state.card)
const missing = computed(() => props.state.missing)
const missingTexts = computed(() => missing.value.map((m) => MISSING_TEXTS[m]))
const needsBirthdate = computed(() => missing.value.some((m) => m === 'BirthDate' || m === 'AgeNotSupported'))
const targetKcal = computed(() => props.target?.kcalTarget ?? null)

// «Mantieni» vale per questa scheda: una nuova pesata può proporre di nuovo
const keptCardId = ref(localStorage.getItem(DISMISSED_KEY))
const keepTarget = (): void => {
  if (!card.value) return
  localStorage.setItem(DISMISSED_KEY, card.value.id)
  keptCardId.value = card.value.id
}

// Solo per un obiettivo nato da questa scheda: uno scelto a mano non va messo in discussione
const proposal = computed(
  () =>
    !!card.value &&
    props.target?.source === 'Energy' &&
    props.target.sourceEnergyCardId !== card.value.id &&
    targetKcal.value !== null &&
    Math.abs(card.value.kcal - targetKcal.value) > PROPOSAL_MIN_KCAL &&
    keptCardId.value !== card.value.id
)

const expenditureText = computed(() => {
  const c = card.value
  if (!c) return ''
  const expenditure = `Dispendio stimato ${Math.round(c.tdeeKcal)} kcal al giorno`
  return c.deficitPct
    ? `${expenditure} − ${c.deficitPct}% (${Math.round(c.tdeeKcal - c.kcal)} kcal).`
    : `${expenditure}, senza deficit: mantenimento.`
})

const values = computed<{ label: string; macro: MacroKey; amount: string; unit: string }[]>(() => {
  const c = card.value
  if (!c) return []
  return [
    { label: 'Calorie', macro: 'energy', amount: String(Math.round(c.kcal)), unit: 'kcal' },
    { label: 'Carboidrati', macro: 'carbs', amount: formatGrams(c.carbsG), unit: 'g' },
    { label: 'Proteine', macro: 'protein', amount: formatGrams(c.proteinG), unit: 'g' },
    { label: 'Fibre', macro: 'fiber', amount: formatGrams(c.fiberG), unit: 'g' },
    { label: 'Grassi', macro: 'fat', amount: formatGrams(c.fatG), unit: 'g' }
  ]
})
</script>

<style scoped>
.energy {
  height: 100%;
  background: var(--c-nutri-panel);
}

.energy__body {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.energy__values {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--nutri-space-3);
}

.energy__value {
  padding-left: var(--nutri-space-3);
  border-left: 3px solid var(--c-control-border);
}

.energy__value--main {
  grid-column: 1 / -1;
}

.energy__value dt,
.energy__meta {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.energy__value dd {
  font-size: 20px;
  font-weight: 650;
  line-height: 1.3;
}

.energy__value--main dd {
  font-size: 32px;
}

.energy__value small {
  color: var(--c-ink-muted);
  font-size: 13px;
  font-weight: 500;
}

.energy__pace {
  display: block;
  margin-top: 6px;
}

.energy__actions {
  display: flex;
  gap: var(--nutri-space-2);
  margin-top: var(--nutri-space-2);
}

.energy__missing {
  margin: 0;
  padding-left: var(--nutri-space-4);
}
</style>
