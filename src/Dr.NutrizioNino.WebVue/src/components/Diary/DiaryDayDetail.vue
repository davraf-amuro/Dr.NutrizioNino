<template>
  <n-space vertical size="medium">
    <div class="day-header">
      <n-text strong class="day-header__title">{{ dayLabel }}</n-text>
      <n-space size="small" class="day-header__actions">
        <n-button size="small" aria-label="Giorno precedente" @click="shiftDay(-1)">◀ Giorno prec.</n-button>
        <n-button size="small" aria-label="Giorno successivo" @click="shiftDay(1)">Giorno succ. ▶</n-button>
        <n-button size="small" @click="emit('close')">Chiudi</n-button>
      </n-space>
    </div>

    <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
      {{ errorMessage }}
    </n-alert>

    <DiaryEntryForm
      :day="day"
      :items="items"
      :sections="sections"
      :is-submitting="isLoading"
      :section-id="presetSectionId"
      @submit="handleAdd"
    />

    <DiaryUnresolvedList
      v-if="unresolved.length"
      :entries="unresolved"
      :food-options="foodOptions"
      @reconcile="handleReconcile"
    />

    <n-empty v-if="!entries.length && !isLoading" description="Nessuna voce registrata per questo giorno." />

    <div v-if="hasTarget" class="progress-grid">
      <MacroProgress
        v-for="p in progressItems"
        :key="p.label"
        :label="p.label"
        :value="p.value"
        :target="p.target"
        :unit="p.unit"
      />
    </div>

    <div class="day-table-wrapper">
      <table class="day-table">
        <thead>
          <tr>
            <th class="col-time">Ora</th>
            <th class="col-name">Nome</th>
            <th class="col-qty">Quantità</th>
            <th v-for="n in nutrients" :key="n.nutrientId" class="col-nutrient">
              {{ n.name }}<br /><small>{{ n.unit }}</small>
            </th>
            <th class="col-actions">Azioni</th>
          </tr>
        </thead>
        <tbody>
          <template v-for="group in groups" :key="group.id ?? 'none'">
            <tr
              class="section-row"
              tabindex="0"
              :aria-expanded="!collapsed[groupKey(group)]"
              @click="toggleSection(groupKey(group))"
              @keydown.enter.prevent="toggleSection(groupKey(group))"
              @keydown.space.prevent="toggleSection(groupKey(group))"
            >
              <td :colspan="3 + nutrients.length">
                <span class="section-toggle">{{ collapsed[groupKey(group)] ? '▶' : '▼' }}</span>
                <strong>{{ group.name }}</strong>
                <span class="section-count">({{ group.entries.length }})</span>
              </td>
              <td class="col-actions">
                <n-button
                  v-if="group.id"
                  size="tiny"
                  type="primary"
                  tertiary
                  :aria-label="`Aggiungi voce in ${group.name}`"
                  @click.stop="selectSection(group.id)"
                >+</n-button>
              </td>
            </tr>

            <template v-if="!collapsed[groupKey(group)]">
              <tr v-for="entry in group.entries" :key="entry.id" class="entry-row">
                <td class="col-time">{{ timeOf(entry) }}</td>
                <td class="col-name">
                  <span>{{ entry.foodName }}</span>
                  <n-tag v-if="entry.recipeId" size="small" type="info" round class="entry-tag">ricetta</n-tag>
                  <n-tag v-else-if="!entry.foodId" size="small" type="warning" round class="entry-tag">Provvisoria</n-tag>
                </td>
                <td class="col-qty">
                  <MeasureInput
                    v-if="editingId === entry.id"
                    v-model:quantity="draftQuantity"
                    v-model:measure-id="draftMeasureId"
                    :measures="measuresOf(entry)"
                    class="entry-input"
                  />
                  <template v-else>{{ formatAmount(entry.grams, entry.measureLabel, entry.measureQuantity) }}</template>
                </td>
                <td v-for="n in nutrients" :key="n.nutrientId" class="col-nutrient">
                  {{ isProvisional(entry) ? PROVISIONAL_CELL : formatNutrient(entryValue(valueMap, entry.id, n.nutrientId)) }}
                </td>
                <td class="col-actions">
                  <n-space v-if="editingId === entry.id" size="small" justify="center" :wrap="false">
                    <n-button size="tiny" type="primary" :disabled="!canSave" @click="saveEdit(entry)">Salva</n-button>
                    <n-button size="tiny" @click="editingId = null">Annulla</n-button>
                  </n-space>
                  <n-space v-else size="small" justify="center" :wrap="false">
                    <n-button size="tiny" @click="startEdit(entry)">Modifica</n-button>
                    <n-button
                      size="tiny"
                      type="error"
                      tertiary
                      :aria-label="`Elimina ${entry.foodName}`"
                      @click="handleDelete(entry)"
                    >✕</n-button>
                  </n-space>
                </td>
              </tr>

              <tr class="section-footer-row">
                <td :colspan="3"><em>Totale {{ group.name }}</em></td>
                <td v-for="n in nutrients" :key="n.nutrientId" class="col-nutrient">
                  {{ formatNutrient(sectionNutrientTotal(valueMap, group.entries, n.nutrientId)) }}
                </td>
                <td></td>
              </tr>
            </template>
          </template>

          <tr class="daily-total-row">
            <td :colspan="3"><strong>Totale giornata</strong></td>
            <td v-for="n in nutrients" :key="n.nutrientId" class="col-nutrient">
              <strong>{{ formatNutrient(dayNutrientTotal(valueMap, groups, n.nutrientId)) }}</strong>
            </td>
            <td></td>
          </tr>

          <tr v-if="hasTarget" class="target-row">
            <td :colspan="3"><em>% obiettivo</em></td>
            <td v-for="n in nutrients" :key="n.nutrientId" class="col-nutrient">
              <n-tag v-if="percentOf(n.name, n.nutrientId) !== null" size="small" :bordered="true" round>
                {{ arrowOf(n.name, n.nutrientId) }} {{ percentOf(n.name, n.nutrientId) }}%
              </n-tag>
              <span v-else>–</span>
            </td>
            <td></td>
          </tr>
          <tr v-else class="target-cta-row">
            <td :colspan="3 + nutrients.length + 1">
              <n-text depth="3">
                Obiettivo non impostato —
                <router-link to="/profile">imposta il tuo obiettivo</router-link>
              </n-text>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <n-text v-if="provisionalCount > 0" depth="3">
      Totali sottostimati: {{ provisionalCount }} {{ provisionalCount === 1 ? 'voce provvisoria' : 'voci provvisorie' }} senza valori.
    </n-text>
  </n-space>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, reactive, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { NAlert, NButton, NEmpty, NSpace, NTag, NText, useDialog, useMessage, useThemeVars } from 'naive-ui'
import DiaryEntryForm from '@/components/Diary/DiaryEntryForm.vue'
import DiaryUnresolvedList from '@/components/Diary/DiaryUnresolvedList.vue'
import MacroProgress from '@/components/Diary/MacroProgress.vue'
import MeasureInput from '@/components/Measures/MeasureInput.vue'
import { formatDayLabel, timeKey } from '@/core/utils/dayKey'
import { formatAmount } from '@/core/utils/formatMeasure'
import { formatNutrient } from '@/core/utils/formatNutrient'
import type {
  CreateDiaryEntryRequest,
  DiaryEntryDto,
  UpdateDiaryEntryRequest
} from '@/Interfaces/diary/DiaryDto'
import { useDiary } from '@/modules/diary/composables/useDiary'
import { useDiaryItems } from '@/modules/diary/composables/useDiaryItems'
import { GRAM_UNIT, KCAL_UNIT, NUTRIENT_NAMES, nutrientIdByName } from '@/modules/diary/diaryAnalysis'
import {
  dayNutrientTotal,
  entryValue,
  hasAnyTarget,
  isProvisional,
  sectionNutrientTotal,
  targetArrow,
  targetPercent,
  type DiarySectionGroup
} from '@/modules/diary/diaryTotals'

const PROVISIONAL_CELL = '–'

const props = defineProps<{ initialDay: string }>()
const emit = defineEmits<{ close: [] }>()

const themeVars = useThemeVars()
const dialog = useDialog()
const message = useMessage()
const {
  day,
  entries,
  nutrients,
  target,
  valueMap,
  unresolved,
  sections,
  groups,
  provisionalCount,
  isLoading,
  errorMessage,
  loadSections,
  loadDay,
  loadUnresolved,
  shiftDay,
  addEntry,
  editEntry,
  removeEntry,
  reconcile
} = useDiary(props.initialDay)
const { items, foodOptions, loadItems } = useDiaryItems()

const dayLabel = computed(() => formatDayLabel(day.value))
const hasTarget = computed(() => hasAnyTarget(target.value))
const timeOf = (entry: DiaryEntryDto): string => timeKey(new Date(entry.eatenAt))

// ── Sezioni: collasso e preselezione nel form ───────────────
const collapsed = reactive<Record<string, boolean>>({})
const groupKey = (group: DiarySectionGroup): string => group.id ?? 'none'
const toggleSection = (key: string) => {
  collapsed[key] = !collapsed[key]
}

const presetSectionId = ref<string | null>(null)
const selectSection = async (sectionId: string) => {
  // Azzera prima, così anche una seconda scelta della stessa sezione viene recepita dal form
  presetSectionId.value = null
  await nextTick()
  presetSectionId.value = sectionId
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

// ── Percentuale sull'obiettivo ──────────────────────────────
const totalOf = (nutrientId: string): number => dayNutrientTotal(valueMap.value, groups.value, nutrientId)
const percentOf = (name: string, nutrientId: string): number | null =>
  targetPercent(name, totalOf(nutrientId), target.value)
const arrowOf = (name: string, nutrientId: string): string =>
  targetArrow(name, totalOf(nutrientId), target.value)

// ── Barre di progresso sui totali del giorno ────────────────
const progressItems = computed(() => {
  const defs = [
    { label: 'Kcal', name: NUTRIENT_NAMES.energy, key: 'kcal', unit: KCAL_UNIT },
    { label: 'Carboidrati', name: NUTRIENT_NAMES.carbs, key: 'carbs', unit: GRAM_UNIT },
    { label: 'Proteine', name: NUTRIENT_NAMES.protein, key: 'protein', unit: GRAM_UNIT },
    { label: 'Grassi', name: NUTRIENT_NAMES.fat, key: 'fat', unit: GRAM_UNIT }
  ] as const
  return defs.map((d) => {
    const id = nutrientIdByName(nutrients.value, d.name)
    return {
      label: d.label,
      unit: d.unit,
      value: id ? totalOf(id) : 0,
      target: target.value?.[d.key]
    }
  })
})

// ── Modifica inline ─────────────────────────────────────────
const editingId = ref<string | null>(null)
const draftQuantity = ref<number | null>(null)
const draftMeasureId = ref<string | null>(null)

const canSave = computed(() => draftQuantity.value !== null && draftQuantity.value > 0)

// Misure della sorgente della voce; le voci provvisorie non ne hanno
const measuresOf = (entry: DiaryEntryDto) => {
  const source = entry.foodId
    ? items.value.find((i) => i.type === 'food' && i.id === entry.foodId)
    : entry.recipeId
      ? items.value.find((i) => i.type === 'recipe' && i.id === entry.recipeId)
      : undefined
  return source?.measures ?? []
}

// Precompila misura e quantità; se la misura è stata cancellata si riparte dai grammi
const startEdit = (entry: DiaryEntryDto) => {
  const stillExists = measuresOf(entry).some((m) => m.id === entry.measureId)
  if (entry.measureId && entry.measureQuantity !== null && stillExists) {
    draftMeasureId.value = entry.measureId
    draftQuantity.value = entry.measureQuantity
  } else {
    draftMeasureId.value = null
    draftQuantity.value = entry.grams
  }
  editingId.value = entry.id
}

const saveEdit = async (entry: DiaryEntryDto) => {
  if (draftQuantity.value === null) return
  const request: UpdateDiaryEntryRequest = draftMeasureId.value
    ? { measureId: draftMeasureId.value, measureQuantity: draftQuantity.value }
    : { grams: draftQuantity.value }
  editingId.value = null
  if (await editEntry(entry.id, request)) message.success('Voce aggiornata.')
}

// ── Handler ─────────────────────────────────────────────────
const handleAdd = async (request: CreateDiaryEntryRequest) => {
  if (await addEntry(request)) message.success('Voce aggiunta.')
}

const handleDelete = (entry: DiaryEntryDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare "${entry.foodName}" (${formatAmount(entry.grams, entry.measureLabel, entry.measureQuantity)}) dal diario?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: async () => {
      if (await removeEntry(entry.id)) message.success('Voce eliminata.')
    }
  })
}

const handleReconcile = async (entry: DiaryEntryDto, foodId: string) => {
  if (await reconcile(entry.id, foodId)) message.success("Voce associata all'alimento.")
}

onMounted(async () => {
  await Promise.all([loadSections(), loadItems(), loadDay(), loadUnresolved()])
})
</script>

<style scoped>
.day-header {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px 12px;
}

.day-header__title {
  flex: 1;
  min-width: 0;
  font-size: 1.1em;
}

.progress-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px 16px;
}

@media (min-width: 640px) {
  .progress-grid {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}

.day-table-wrapper {
  overflow-x: auto;
  border-radius: 6px;
  border: 1px solid v-bind('themeVars.dividerColor');
}

.day-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
  background: v-bind('themeVars.tableColor');
  color: v-bind('themeVars.textColor1');
}

.day-table th,
.day-table td {
  padding: 6px 10px;
  border-bottom: 1px solid v-bind('themeVars.dividerColor');
  white-space: nowrap;
}

.day-table thead th {
  background: v-bind('themeVars.tableHeaderColor');
  color: v-bind('themeVars.textColor1');
  font-weight: 600;
  text-align: left;
  position: sticky;
  top: 0;
  z-index: 1;
}

.col-time { min-width: 60px; font-variant-numeric: tabular-nums; }
.col-name { min-width: 160px; }
.col-qty { text-align: right; min-width: 120px; }
.col-nutrient { text-align: right; min-width: 80px; }
.col-actions { text-align: center; min-width: 120px; }

.entry-tag { margin-left: 8px; }
.entry-input { min-width: 220px; }

.section-row {
  background: v-bind('themeVars.actionColor');
  cursor: pointer;
  user-select: none;
}
.section-row:hover { filter: brightness(0.97); }
.section-toggle { margin-right: 8px; font-size: 11px; }
.section-count { margin-left: 6px; color: v-bind('themeVars.textColor3'); font-size: 12px; }

.entry-row:hover td { background: v-bind('themeVars.hoverColor'); }

.section-footer-row td {
  background: v-bind('themeVars.tableHeaderColor');
  color: v-bind('themeVars.textColor2');
  font-style: italic;
  border-top: 1px solid v-bind('themeVars.dividerColor');
}

.daily-total-row td {
  background: v-bind('themeVars.actionColor');
  color: v-bind('themeVars.textColor1');
  border-top: 2px solid v-bind('themeVars.dividerColor');
}
</style>
