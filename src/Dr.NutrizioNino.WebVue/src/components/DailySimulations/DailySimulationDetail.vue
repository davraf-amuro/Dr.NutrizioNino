<template>
  <n-space vertical size="medium">
    <!-- Header: nome modificabile + azioni -->
    <div class="sim-header">
      <n-input
        v-model:value="editableName"
        :loading="isSavingName"
        :input-props="{ 'aria-label': 'Nome della simulazione' }"
        class="sim-header__name"
        @blur="handleSaveName"
        @keyup.enter="handleSaveName"
      />
      <n-space size="small">
        <n-button size="small" @click="emit('compare')">Confronta</n-button>
        <n-button size="small" @click="showChart = true">Grafico</n-button>
        <n-button size="small" @click="emit('close')">Chiudi</n-button>
      </n-space>
    </div>

    <!-- Aggiungi voce (IN ALTO) -->
    <n-card size="small" title="Aggiungi voce">
      <n-grid responsive="screen" cols="1 s:2" :x-gap="12">
        <n-gi span="1 s:2">
          <n-form-item label="Sezione">
            <n-select v-model:value="newEntry.sectionId" :options="sectionOptions" />
          </n-form-item>
        </n-gi>
        <n-gi>
          <n-form-item label="Cerca">
            <n-select
              v-model:value="newEntry.combinedSourceKey"
              :options="combinedOptions"
              filterable
              clearable
              placeholder="Seleziona alimento o ricetta..."
            />
          </n-form-item>
        </n-gi>
        <n-gi>
          <n-form-item :label="`Quantità (${selectedUnit ?? 'g'})`">
            <n-input-number
              v-model:value="newEntry.quantityGrams"
              :min="0.1"
              :precision="1"
              :show-button="false"
              style="width: 100%"
            />
          </n-form-item>
        </n-gi>
        <n-gi span="1 s:2">
          <n-button
            type="primary"
            :loading="isAdding"
            :disabled="!newEntry.combinedSourceKey || !newEntry.quantityGrams"
            @click="handleAddEntry"
          >
            Aggiungi
          </n-button>
        </n-gi>
      </n-grid>
    </n-card>

    <!-- Risultati: totali ricalcolati a ogni modifica delle quantità -->
    <n-card v-if="nutrientColumns.length" size="small" title="Totale simulato">
      <div class="sim-summary">
        <MacroProgress
          v-for="m in macroTotals"
          :key="m.macro"
          :label="m.label"
          :value="m.value"
          :target="m.target"
          :unit="m.unit"
          :macro="m.macro"
        />
      </div>
    </n-card>

    <!-- Griglia padre-figlio -->
    <div class="sim-table-wrapper">
      <table class="sim-table">
        <thead>
          <tr>
            <th class="col-name">Nome</th>
            <th class="col-qty">Qtà (g)</th>
            <th v-for="col in nutrientColumns" :key="col.name" class="col-nutrient">
              {{ col.name }}<br /><small>{{ col.unit }}</small>
            </th>
            <th class="col-actions">Azioni</th>
          </tr>
        </thead>
        <tbody>
          <template v-for="section in simulation.sections" :key="section.sectionId">
            <!-- Riga sezione (padre) -->
            <tr
              class="section-row"
              tabindex="0"
              :aria-expanded="!collapsed[section.sectionId]"
              @click="toggleSection(section.sectionId)"
              @keydown.enter.self.prevent="toggleSection(section.sectionId)"
              @keydown.space.self.prevent="toggleSection(section.sectionId)"
            >
              <td :colspan="2 + nutrientColumns.length">
                <span class="section-toggle">{{ collapsed[section.sectionId] ? '▶' : '▼' }}</span>
                <strong>{{ section.sectionName }}</strong>
                <span class="section-count">({{ section.entries.length }})</span>
              </td>
              <td class="col-actions">
                <n-button
                  size="tiny"
                  type="primary"
                  tertiary
                  :aria-label="`Aggiungi voce in ${section.sectionName}`"
                  @click.stop="selectSection(section.sectionId)"
                >+</n-button>
              </td>
            </tr>

            <!-- Righe figlie (entries) -->
            <template v-if="!collapsed[section.sectionId]">
              <tr v-for="entry in section.entries" :key="entry.id" class="entry-row">
                <td>{{ entry.sourceName }}</td>
                <td class="col-qty">
                  <n-input-number
                    :value="entry.quantityGrams"
                    :min="0.1"
                    :precision="1"
                    size="small"
                    :show-button="false"
                    :input-props="{ 'aria-label': `Quantità in grammi di ${entry.sourceName}` }"
                    class="entry-quantity"
                    @update:value="(v) => v && handleUpdateQuantity(entry.id, v)"
                  />
                </td>
                <td v-for="col in nutrientColumns" :key="col.name" class="col-nutrient">
                  {{ formatNutrient(getNutrientValue(entry, col.name)) }}
                </td>
                <td class="col-actions">
                  <n-button
                    size="tiny"
                    type="error"
                    tertiary
                    :aria-label="`Elimina ${entry.sourceName}`"
                    @click="handleDeleteEntry(entry.id)">✕</n-button>
                </td>
              </tr>

              <!-- Footer sezione -->
              <tr class="section-footer-row">
                <td><em>Totale {{ section.sectionName }}</em></td>
                <td class="col-qty">{{ formatNutrient(sectionQtyTotal(section)) }}</td>
                <td v-for="col in nutrientColumns" :key="col.name" class="col-nutrient">
                  {{ formatNutrient(sectionNutrientTotal(section, col.name)) }}
                </td>
                <td></td>
              </tr>
            </template>
          </template>

          <!-- Totale giornata -->
          <tr class="daily-total-row">
            <td><strong>Totale giornata</strong></td>
            <td class="col-qty"><strong>{{ formatNutrient(dailyQtyTotal) }}</strong></td>
            <td v-for="col in nutrientColumns" :key="col.name" class="col-nutrient">
              <strong>{{ formatNutrient(dailyNutrientTotal(col.name)) }}</strong>
            </td>
            <td></td>
          </tr>

          <!-- % Fabbisogno personale -->
          <tr v-if="target" class="target-row">
            <td><em>% Fabbisogno</em></td>
            <td class="col-qty"></td>
            <td v-for="col in nutrientColumns" :key="col.name" class="col-nutrient">
              <n-tag v-if="targetPercent(col.name) !== null" size="small" :bordered="true" round>
                {{ targetArrow(col.name) }} {{ targetPercent(col.name) }}%
              </n-tag>
              <span v-else>–</span>
            </td>
            <td></td>
          </tr>
          <tr v-else class="target-cta-row">
            <td :colspan="2 + nutrientColumns.length + 1">
              <n-text depth="3">
                Fabbisogno non impostato —
                <router-link to="/profile">imposta il tuo fabbisogno</router-link>
              </n-text>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Modal grafico -->
    <DailySimulationChart
      v-if="showChart"
      v-model:show="showChart"
      :simulation="simulation"
      :target="target"
    />
  </n-space>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import {
  NButton, NCard, NFormItem, NGi, NGrid, NInput, NInputNumber,
  NSelect, NSpace, NTag, NText, type SelectOption
} from 'naive-ui'
import { formatNutrient } from '@/core/utils/formatNutrient'
import type { DailySimulationDetailDto, DailySimulationEntryDto, DailySimulationSectionDto } from '@/Interfaces/dailySimulations/DailySimulationDto'
import { getFoodsDashboard } from '@/modules/foods/api/foods.api'
import { getRecipesDashboard } from '@/modules/recipes/api/recipes.api'
import { addEntry, updateEntryQuantity, deleteEntry, renameSimulation } from '@/modules/dailySimulations/api/dailySimulations.api'
import type { AddSimulationEntryRequest } from '@/Interfaces/dailySimulations/DailySimulationDto'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import type { NutritionalTargetDto } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'
import { getMyNutritionalTarget } from '@/modules/nutritionalTarget/api/nutritionalTarget.api'
import { getTargetValue } from '@/modules/nutritionalTarget/targetMapping'
import { sortNutrients } from '@/core/utils/sortNutrients'
import { useSectionConfigs } from '@/modules/sectionConfigs/composables/useSectionConfigs'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import type { MacroKey } from '@/core/theme/macros'
import { GRAM_UNIT, KCAL_UNIT, NUTRIENT_NAMES } from '@/modules/diary/diaryAnalysis'
import DailySimulationChart from './DailySimulationChart.vue'

const props = defineProps<{ simulation: DailySimulationDetailDto }>()
const emit = defineEmits<{
  close: []
  refresh: []
  compare: []
}>()

// ── Nome modificabile ───────────────────────────────────────
const editableName = ref(props.simulation.name)
const isSavingName = ref(false)

watch(() => props.simulation.name, (v) => { editableName.value = v })

const handleSaveName = async () => {
  const name = editableName.value.trim()
  if (!name || name === props.simulation.name) return
  isSavingName.value = true
  try {
    await renameSimulation(props.simulation.id, name)
    emit('refresh')
  } finally {
    isSavingName.value = false
  }
}

// ── Aggiunta voce ────────────────────────────────────────────
const isAdding = ref(false)
const showChart = ref(false)

// combinedSourceKey: "food:<id>" | "recipe:<id>"
const newEntry = reactive<{ sectionId: string; combinedSourceKey: string; quantityGrams: number }>({
  sectionId: '',
  combinedSourceKey: '',
  quantityGrams: 100
})

const { sectionOptions, loadSectionConfigs } = useSectionConfigs()

const foodData = ref<FoodDashboardDto[]>([])
const recipeData = ref<FoodDashboardDto[]>([])

interface CombinedOption extends SelectOption { sourceType: number; unit: string }

const combinedOptions = computed<CombinedOption[]>(() => [
  ...foodData.value.map((f) => ({ label: `${f.name} (${f.abbreviation})`, value: `food:${f.id}`, sourceType: 0, unit: f.abbreviation })),
  ...recipeData.value.map((r) => ({ label: `${r.name} (${r.abbreviation})`, value: `recipe:${r.id}`, sourceType: 1, unit: r.abbreviation }))
])

const selectedOption = computed<CombinedOption | undefined>(() =>
  combinedOptions.value.find((o) => o.value === newEntry.combinedSourceKey)
)
const selectedUnit = computed<string | undefined>(() => selectedOption.value?.unit)

onMounted(async () => {
  await Promise.all([getFoodsDashboard(), getRecipesDashboard(), loadSectionConfigs()]).then(([foods, recipes]) => {
    foodData.value = foods
    recipeData.value = recipes
  })
  // Pre-seleziona la prima sezione attiva
  if (!newEntry.sectionId && sectionOptions.value.length > 0) {
    newEntry.sectionId = String(sectionOptions.value[0].value ?? '')
  }
})

// Auto-popola la quantità default quando si seleziona un item dalla lista unificata
watch(() => newEntry.combinedSourceKey, (key) => {
  if (!key || !selectedOption.value) return
  const [type, id] = key.split(':')
  const data = type === 'food' ? foodData.value : recipeData.value
  const item = data.find((d) => d.id === id)
  if (item?.quantity) newEntry.quantityGrams = item.quantity
})

const handleAddEntry = async () => {
  if (!newEntry.combinedSourceKey || !newEntry.quantityGrams) return
  const [type, id] = newEntry.combinedSourceKey.split(':')
  const dto: AddSimulationEntryRequest = {
    sectionId: newEntry.sectionId,
    sourceType: type === 'food' ? 0 : 1,
    sourceId: id,
    quantityGrams: newEntry.quantityGrams
  }
  isAdding.value = true
  try {
    await addEntry(props.simulation.id, dto)
    newEntry.combinedSourceKey = ''
    newEntry.quantityGrams = 100
    emit('refresh')
  } finally {
    isAdding.value = false
  }
}

// Pulsante + sulla riga sezione: pre-seleziona la sezione nel form
const selectSection = (sectionId: string) => {
  newEntry.sectionId = sectionId
  // Porta il focus al form "Aggiungi voce" scrollando in cima
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

// ── Collapse sezioni ─────────────────────────────────────────
const collapsed = reactive<Record<string, boolean>>({})

const toggleSection = (sectionId: string) => {
  collapsed[sectionId] = !collapsed[sectionId]
}

// ── Colonne nutrienti dinamiche ──────────────────────────────
interface NutrientColumn { name: string; positionOrder: number; unit: string }

const nutrientColumns = computed<NutrientColumn[]>(() => {
  const seen = new Map<string, NutrientColumn>()
  for (const section of props.simulation.sections) {
    for (const entry of section.entries) {
      for (const n of entry.nutrients) {
        if (!seen.has(n.name)) {
          seen.set(n.name, { name: n.name, positionOrder: n.positionOrder, unit: n.unitAbbreviation })
        }
      }
    }
  }
  return sortNutrients([...seen.values()])
})

// ── Helpers calcolo ──────────────────────────────────────────
const getNutrientValue = (entry: DailySimulationEntryDto, nutrientName: string): number => {
  const n = entry.nutrients.find((x) => x.name === nutrientName)
  return n?.quantity ?? 0
}


const sectionQtyTotal = (section: DailySimulationSectionDto): number =>
  section.entries.reduce((sum, e) => sum + e.quantityGrams, 0)

const sectionNutrientTotal = (section: DailySimulationSectionDto, nutrientName: string): number =>
  section.entries.reduce((sum, e) => sum + getNutrientValue(e, nutrientName), 0)

const dailyQtyTotal = computed(() =>
  props.simulation.sections.reduce((sum, s) => sum + sectionQtyTotal(s), 0)
)

const dailyNutrientTotal = (nutrientName: string): number =>
  props.simulation.sections.reduce((sum, s) => sum + sectionNutrientTotal(s, nutrientName), 0)

// ── Fabbisogno personale ──────────────────────────────────────
const target = ref<NutritionalTargetDto | null>(null)

onMounted(async () => {
  target.value = await getMyNutritionalTarget()
})

// Percentuale assunta rispetto al fabbisogno per il nutriente; null se non mappato o non impostato
const targetPercent = (nutrientName: string): number | null => {
  const value = getTargetValue(target.value, nutrientName)
  if (!value) return null
  return Math.round((dailyNutrientTotal(nutrientName) / value) * 100)
}

// Energia e macro in evidenza: stessi totali e stesso fabbisogno della tabella
const MACROS: { macro: MacroKey; name: string; label: string; unit: string }[] = [
  { macro: 'energy', name: NUTRIENT_NAMES.energy, label: 'Kcal', unit: KCAL_UNIT },
  { macro: 'carbs', name: NUTRIENT_NAMES.carbs, label: 'Carboidrati', unit: GRAM_UNIT },
  { macro: 'protein', name: NUTRIENT_NAMES.protein, label: 'Proteine', unit: GRAM_UNIT },
  { macro: 'fat', name: NUTRIENT_NAMES.fat, label: 'Grassi', unit: GRAM_UNIT }
]
const macroTotals = computed(() =>
  MACROS.map((m) => ({
    ...m,
    value: dailyNutrientTotal(m.name),
    target: getTargetValue(target.value, m.name)
  }))
)

// Freccia neutra (non colorata) per enfatizzare scostamenti marcati, senza semantica di allarme
const targetArrow = (nutrientName: string): string => {
  const pct = targetPercent(nutrientName)
  if (pct === null) return ''
  if (pct > 110) return '▲'
  if (pct < 90) return '▼'
  return ''
}

// ── Handlers entry ────────────────────────────────────────────
const handleUpdateQuantity = async (entryId: string, quantityGrams: number) => {
  await updateEntryQuantity(props.simulation.id, entryId, quantityGrams)
  emit('refresh')
}

const handleDeleteEntry = async (entryId: string) => {
  await deleteEntry(props.simulation.id, entryId)
  emit('refresh')
}
</script>

<style scoped>
.sim-table-wrapper {
  overflow-x: auto;
  border-radius: var(--nutri-radius-card);
  border: 1px solid var(--c-panel-line);
}

.sim-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
  background: var(--c-surface);
  color: var(--c-ink);
}

.sim-table th,
.sim-table td {
  padding: 6px 10px;
  border-bottom: 1px solid var(--c-panel-line);
  white-space: nowrap;
}

.sim-table thead th {
  background: var(--c-nutri-panel);
  color: var(--c-ink);
  font-weight: 600;
  text-align: left;
  position: sticky;
  top: 0;
  z-index: 1;
}

.col-qty { text-align: right; min-width: 90px; }
.col-nutrient { text-align: right; min-width: 80px; }
.col-actions { text-align: center; min-width: 60px; }
.col-name { min-width: 160px; }

.section-row {
  background: var(--c-nutri-panel);
  cursor: pointer;
  user-select: none;
}
.section-row:hover { background: var(--c-nutri-hover); }
.section-row:focus-visible { outline-offset: calc(-1 * var(--focus-ring-width)); }
.section-toggle { margin-right: 8px; font-size: 11px; }
.section-count { margin-left: 6px; color: var(--c-ink-muted); font-size: 12px; }

.entry-row:hover td { background: var(--c-nutri-hover); }

.section-footer-row td {
  background: var(--c-nutri-panel);
  color: var(--c-ink);
  font-style: italic;
  border-top: 1px solid var(--c-panel-line);
}

.daily-total-row td {
  background: var(--c-nutri-panel);
  color: var(--c-ink);
  border-top: 2px solid var(--c-panel-line);
}

.sim-header {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px;
}

.sim-header__name {
  flex: 1 1 240px;
  min-width: 0;
  font-size: 17px;
  font-weight: 600;
}

.sim-summary {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 220px), 1fr));
  gap: var(--nutri-space-4);
}

/* Unici valori modificabili della tabella */
.entry-quantity {
  width: 80px;
}
</style>
