<template>
  <n-card title="Scheda Sciaudone" size="large" class="sciaudone-panel">
    <n-space v-if="card" vertical size="medium">
      <n-grid :cols="2" :x-gap="12" :y-gap="12">
        <n-gi v-for="value in values" :key="value.label">
          <div class="sciaudone-value">
            <n-text depth="3" class="sciaudone-label">{{ value.label }}</n-text>
            <n-text class="sciaudone-number">{{ formatNumber(value.amount) }} {{ value.unit }}</n-text>
            <n-text v-if="value.note" depth="3" class="sciaudone-note">{{ value.note }}</n-text>
          </div>
        </n-gi>
      </n-grid>

      <n-text v-if="hasResidual" depth="3" class="sciaudone-meta">
        Carboidrati a quota residua: (kcal − 4 × proteine − 9 × grassi) / 4. Con la formula originale
        (kcal − 990) / 4 sarebbero {{ formatNumber(card.carbsG) }} g.
      </n-text>

      <n-alert v-for="w in warningTexts" :key="w" type="info" :show-icon="true" :bordered="false">
        {{ w }}
      </n-alert>

      <n-text depth="3" class="sciaudone-meta">
        Calcolata il {{ formatDate(card.computedAt) }} {{ basisText }}
      </n-text>

      <n-popconfirm positive-text="Usa la scheda" negative-text="Annulla" @positive-click="emit('apply')">
        <template #trigger>
          <n-button secondary :loading="applying">Usa la scheda come obiettivo</n-button>
        </template>
        L'obiettivo giornaliero diventa: {{ formatNumber(card.kcal) }} kcal, {{ formatNumber(carbsForTarget) }} g
        carboidrati, {{ formatNumber(card.proteinG) }} g proteine, {{ formatNumber(card.fatG) }} g grassi.
      </n-popconfirm>

      <n-alert type="warning" :show-icon="true" :bordered="false">
        Stima generica calcolata con formule fisse: non sostituisce una consulenza nutrizionale.
      </n-alert>
    </n-space>

    <n-text v-else depth="3">
      Nessuna scheda disponibile. Registra una misurazione con peso ideale e altezza per generarla.
    </n-text>
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NAlert, NButton, NCard, NGi, NGrid, NPopconfirm, NSpace, NText } from 'naive-ui'
import type { SciaudoneCardDto, SciaudoneCardWarning } from '@/Interfaces/userProfile/SciaudoneCardDto'

const props = defineProps<{
  card: SciaudoneCardDto | null
  applying?: boolean
}>()

const emit = defineEmits<{ apply: [] }>()

// Riferimenti mostrati negli avvisi: stessi valori di SciaudoneFormula nel backend
// (FatMinKcalShare, FatMinGramsPerKg, KcalMinWarning, IdealWeightFormulaVersion)
const FAT_MIN_KCAL_SHARE_PERCENT = 20
const FAT_MIN_GRAMS_PER_KG = 0.5
const KCAL_MIN_WARNING = 1200
const IDEAL_WEIGHT_FORMULA_VERSION = 3
const PERCENT = 100

const hasResidual = computed(() => props.card?.carbsResidualG != null)

/** Carboidrati che finiscono nell'obiettivo: quota residua se disponibile, come fa il backend. */
const carbsForTarget = computed(() => props.card?.carbsResidualG ?? props.card?.carbsG ?? 0)

/** Peso su cui sono calcolate kcal e grassi: ideale dalla versione 3, attuale prima. */
const isIdealBasis = computed(() => (props.card?.formulaVersion ?? 0) >= IDEAL_WEIGHT_FORMULA_VERSION)

const basisText = computed(() => {
  const card = props.card
  if (!card) return ''
  const ideal = `${formatNumber(card.idealWeightKg)} kg`
  const current = card.weightKg == null ? '' : ` (peso attuale ${formatNumber(card.weightKg)} kg)`
  return isIdealBasis.value
    ? `sul peso ideale ${ideal}${current}.`
    : `su peso attuale ${formatNumber(card.weightKg ?? 0)} kg e peso ideale ${ideal}.`
})

const perKgNote = (value: number | null | undefined): string | undefined =>
  value == null ? undefined : `${formatNumber(value)} g/kg di peso ${isIdealBasis.value ? 'ideale' : 'attuale'}`

/** Valori della scheda; i g/kg sono solo informativi. */
const values = computed(() => {
  const card = props.card
  if (!card) return []
  const fatShare = card.fatKcalShare == null ? '' : ` · ${Math.round(card.fatKcalShare * PERCENT)}% kcal`
  return [
    { label: 'Calorie', amount: card.kcal, unit: 'kcal', note: undefined },
    { label: 'Proteine', amount: card.proteinG, unit: 'g', note: `${formatNumber(card.proteinG / card.idealWeightKg)} g/kg di peso ideale` },
    { label: 'Grassi', amount: card.fatG, unit: 'g', note: (perKgNote(card.fatGPerKg) ?? '') + fatShare },
    { label: 'Fibre', amount: card.fiberG, unit: 'g', note: undefined },
    { label: 'Carboidrati', amount: carbsForTarget.value, unit: 'g', note: perKgNote(card.carbsGPerKg) }
  ]
})

/** Avvisi non bloccanti, in tono neutro. */
const warningTexts = computed(() => {
  const card = props.card
  if (!card) return []
  const texts: Record<SciaudoneCardWarning, string> = {
    FatBelowKcalShare: `I grassi coprono il ${Math.round((card.fatKcalShare ?? 0) * PERCENT)}% delle calorie: il riferimento comune è almeno il ${FAT_MIN_KCAL_SHARE_PERCENT}%.`,
    FatBelowGramsPerKg: `I grassi sono ${formatNumber(card.fatGPerKg ?? 0)} g/kg di peso: il riferimento comune è almeno ${formatNumber(FAT_MIN_GRAMS_PER_KG)} g/kg.`,
    KcalBelowMinimum: `Le calorie della scheda sono ${formatNumber(card.kcal)}: sotto le ${KCAL_MIN_WARNING} kcal conviene confrontarsi con un professionista.`
  }
  return card.warnings.map((w) => texts[w])
})

/** Una o due cifre decimali, come i valori persistiti a database e i rapporti. */
const formatNumber = (value: number): string => value.toLocaleString('it-IT', { maximumFractionDigits: 2 })

const formatDate = (value: string): string => new Date(value).toLocaleDateString('it-IT')
</script>

<style scoped>
.sciaudone-panel {
  height: 100%;
}

.sciaudone-value {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.sciaudone-label {
  font-size: 12px;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.sciaudone-number {
  font-size: 18px;
  font-weight: 600;
}

.sciaudone-note,
.sciaudone-meta {
  font-size: 12px;
}
</style>
