<template>
  <section class="measures" aria-labelledby="measures-title">
    <n-h4 id="measures-title" class="measures__title">Misure</n-h4>
    <n-text depth="3" class="measures__hint">
      Es. cucchiaio = 20 g. Raso e colmo sono misure diverse.
    </n-text>

    <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false" role="alert">
      {{ errorMessage }}
    </n-alert>

    <n-spin :show="isLoading">
      <n-empty v-if="!measures.length && !isLoading" size="small" description="Nessuna misura." />

      <div v-for="measure in measures" :key="measure.id" class="measures__row">
        <template v-if="editingId !== measure.id">
          <n-text strong class="measures__name">{{ measure.name }}</n-text>
          <n-text>{{ formatGrams(measure.grams) }}</n-text>
          <div class="measures__actions">
            <n-button size="small" class="touch-target" @click="startEdit(measure)">
              Modifica
            </n-button>
            <n-button
              size="small"
              type="error"
              tertiary
              class="touch-target"
              :aria-label="`Elimina la misura ${measure.name}`"
              @click="removeMeasure(measure)"
            >
              Elimina
            </n-button>
          </div>
        </template>
        <template v-else>
          <n-input
            v-model:value="draftName"
            :maxlength="MEASURE_NAME_MAX_LENGTH"
            class="measures__name-input"
            placeholder="Nome (es. cucchiaio)"
            :input-props="{ 'aria-label': 'Nome della misura' }"
          />
          <n-input-number
            v-model:value="draftGrams"
            :min="MEASURE_GRAMS_MIN"
            :max="MEASURE_GRAMS_MAX"
            :show-button="false"
            class="measures__grams-input"
            :input-props="{ 'aria-label': 'Grammi della misura' }"
          >
            <template #suffix>g</template>
          </n-input-number>
          <div class="measures__actions">
            <n-button
              size="small"
              type="primary"
              class="touch-target"
              :disabled="!canSaveDraft"
              @click="saveEdit(measure)"
            >
              Salva
            </n-button>
            <n-button size="small" class="touch-target" @click="editingId = null">
              Annulla
            </n-button>
          </div>
        </template>
      </div>
    </n-spin>

    <form class="measures__add" @submit.prevent="addMeasure">
      <n-input
        v-model:value="newName"
        :maxlength="MEASURE_NAME_MAX_LENGTH"
        class="measures__name-input"
        placeholder="Nome (es. cucchiaio)"
        :input-props="{ 'aria-label': 'Nome della nuova misura' }"
      />
      <n-input-number
        v-model:value="newGrams"
        :min="MEASURE_GRAMS_MIN"
        :max="MEASURE_GRAMS_MAX"
        :show-button="false"
        class="measures__grams-input"
        :input-props="{ 'aria-label': 'Grammi della nuova misura' }"
      >
        <template #suffix>g</template>
      </n-input-number>
      <n-button type="primary" attr-type="submit" class="touch-target" :disabled="!canAdd">
        Aggiungi misura
      </n-button>
    </form>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { NAlert, NButton, NEmpty, NH4, NInput, NInputNumber, NSpin, NText } from 'naive-ui'
import { formatGrams } from '@/core/utils/formatMeasure'
import {
  MEASURE_GRAMS_MAX,
  MEASURE_GRAMS_MIN,
  MEASURE_NAME_MAX_LENGTH
} from '@/modules/measures/measureLimits'
import type { MeasureSourceType, PortionMeasureDto } from '@/Interfaces/measures/PortionMeasureDto'
import { useMeasures } from '@/modules/measures/composables/useMeasures'

const props = defineProps<{
  sourceType: MeasureSourceType
  sourceId: string
}>()

const { measures, isLoading, errorMessage, load, add, edit, remove } = useMeasures()

const newName = ref('')
const newGrams = ref<number | null>(null)
const editingId = ref<string | null>(null)
const draftName = ref('')
const draftGrams = ref<number | null>(null)

const isValid = (name: string, grams: number | null): boolean =>
  name.trim().length > 0 && grams !== null && grams > 0 && grams <= MEASURE_GRAMS_MAX

const canAdd = computed(() => isValid(newName.value, newGrams.value))
const canSaveDraft = computed(() => isValid(draftName.value, draftGrams.value))

// Le nuove misure vanno in coda all'elenco esistente
const nextOrder = (): number =>
  measures.value.reduce((max, m) => Math.max(max, m.displayOrder), 0) + 1

const addMeasure = async () => {
  if (!canAdd.value || newGrams.value === null) return
  const done = await add(props.sourceType, props.sourceId, {
    name: newName.value.trim(),
    grams: newGrams.value,
    displayOrder: nextOrder()
  })
  if (done) {
    newName.value = ''
    newGrams.value = null
  }
}

const startEdit = (measure: PortionMeasureDto) => {
  editingId.value = measure.id
  draftName.value = measure.name
  draftGrams.value = measure.grams
}

const saveEdit = async (measure: PortionMeasureDto) => {
  if (!canSaveDraft.value || draftGrams.value === null) return
  const done = await edit(measure.id, {
    name: draftName.value.trim(),
    grams: draftGrams.value,
    displayOrder: measure.displayOrder
  })
  if (done) editingId.value = null
}

const removeMeasure = async (measure: PortionMeasureDto) => {
  await remove(measure.id)
}

watch(
  () => [props.sourceType, props.sourceId] as const,
  ([type, id]) => {
    editingId.value = null
    void load(type, id)
  },
  { immediate: true }
)
</script>

<style scoped>
.measures {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.measures__title {
  margin: 0;
}

.measures__row,
.measures__add {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px 12px;
  padding: 4px 0;
  border-bottom: 1px solid var(--c-panel-line);
}

.measures__add {
  border-bottom: none;
}

.measures__name {
  flex: 1 1 160px;
}

.measures__name-input {
  flex: 1 1 160px;
  min-width: 0;
}

.measures__grams-input {
  width: 120px;
}

.measures__actions {
  display: flex;
  gap: 8px;
}

.touch-target {
  min-height: 44px;
  min-width: 44px;
}
</style>
