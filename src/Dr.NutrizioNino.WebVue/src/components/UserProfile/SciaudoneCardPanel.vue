<template>
  <n-card title="Scheda Sciaudone" size="large" class="sheet">
    <template v-if="card" #header-extra>
      <n-tag size="small" round>Calcolata</n-tag>
    </template>

    <div v-if="card" class="sheet__body">
      <p class="sheet__meta">Calcolata il {{ formatDate(card.computedAt) }} {{ basisText }}</p>

      <dl class="sheet__values">
        <div
          v-for="value in values"
          :key="value.label"
          class="sheet__value"
          :class="{ 'sheet__value--main': value.macro === 'energy' }"
          :style="{ borderLeftColor: value.macro ? macroCssColor(value.macro) : undefined }"
        >
          <dt>{{ value.label }}</dt>
          <dd class="num">{{ formatNumber(value.amount) }} <small>{{ value.unit }}</small></dd>
          <dd v-if="value.note" class="sheet__note">{{ value.note }}</dd>
        </div>
      </dl>

      <p v-if="hasResidual" class="sheet__meta">
        Carboidrati a quota residua: (kcal − 4 × proteine − 9 × grassi) / 4. Con la formula originale
        (kcal − 990) / 4 sarebbero {{ formatNumber(card.carbsG) }} g.
      </p>

      <n-alert v-for="w in warningTexts" :key="w" type="info" :show-icon="true" :bordered="false">
        {{ w }}
      </n-alert>

      <n-alert type="warning" :show-icon="true" :bordered="false">
        Stima generica calcolata con formule fisse: non sostituisce una consulenza nutrizionale.
      </n-alert>

      <n-popconfirm positive-text="Usa la scheda" negative-text="Annulla" @positive-click="emit('apply')">
        <template #trigger>
          <n-button type="primary" ghost block :loading="applying">
            <template #icon><AppIcon name="target" :size="18" /></template>
            Usa la scheda come obiettivo
          </n-button>
        </template>
        L'obiettivo giornaliero diventa: {{ formatNumber(card.kcal) }} kcal, {{ formatNumber(carbsForTarget) }} g
        carboidrati, {{ formatNumber(card.proteinG) }} g proteine, {{ formatNumber(card.fatG) }} g grassi.
      </n-popconfirm>
    </div>

    <EmptyState
      v-else
      icon="target"
      title="Nessuna scheda disponibile"
      description="Registra una misurazione con peso ideale e altezza per generarla."
    />
  </n-card>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { NAlert, NButton, NCard, NPopconfirm, NTag } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'
import EmptyState from '@/components/shared/EmptyState.vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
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

interface SheetValue {
  label: string
  /** Assente per le fibre, che non sono un macro con colore proprio. */
  macro?: MacroKey
  amount: number
  unit: string
  note?: string
}

/** Valori della scheda; i g/kg sono solo informativi. */
const values = computed<SheetValue[]>(() => {
  const card = props.card
  if (!card) return []
  const fatShare = card.fatKcalShare == null ? '' : ` · ${Math.round(card.fatKcalShare * PERCENT)}% kcal`
  return [
    { label: 'Calorie', macro: 'energy', amount: card.kcal, unit: 'kcal', note: undefined },
    { label: 'Proteine', macro: 'protein', amount: card.proteinG, unit: 'g', note: `${formatNumber(card.proteinG / card.idealWeightKg)} g/kg di peso ideale` },
    { label: 'Grassi', macro: 'fat', amount: card.fatG, unit: 'g', note: (perKgNote(card.fatGPerKg) ?? '') + fatShare },
    { label: 'Fibre', amount: card.fiberG, unit: 'g', note: undefined },
    { label: 'Carboidrati', macro: 'carbs', amount: carbsForTarget.value, unit: 'g', note: perKgNote(card.carbsGPerKg) }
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
/* Riepilogo in sola lettura: fondo pieno, senza campi, per distinguerlo dai form accanto */
.sheet {
  height: 100%;
  background: var(--c-nutri-panel);
}

.sheet__body {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.sheet__values {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--nutri-space-3);
}

.sheet__value {
  padding-left: var(--nutri-space-3);
  border-left: 3px solid var(--c-control-border);
}

.sheet__value--main {
  grid-column: 1 / -1;
}

.sheet__value dt,
.sheet__note,
.sheet__meta {
  color: var(--c-ink-muted);
  font-size: 13px;
}

.sheet__value dd:not(.sheet__note) {
  font-size: 20px;
  font-weight: 650;
  line-height: 1.3;
}

.sheet__value--main dd:not(.sheet__note) {
  font-size: 32px;
}

.sheet__value small {
  color: var(--c-ink-muted);
  font-size: 13px;
  font-weight: 500;
}
</style>
