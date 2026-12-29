<template>
  <div class="page">
    <PageHeader title="Simulazioni" subtitle="Prova un piano giornaliero e confrontalo con il tuo fabbisogno">
      <template #actions>
        <n-button
          v-if="!currentDetail && !showCreate"
          type="primary"
          :loading="isLoading"
          @click="showCreate = true"
        >
          Nuova simulazione
        </n-button>
      </template>
    </PageHeader>

    <ErrorState v-if="errorMessage" :message="errorMessage" />

    <!-- Form creazione -->
    <n-card v-if="showCreate" title="Nuova simulazione" size="large">
      <n-form-item label="Nome">
        <n-input
          v-model:value="newName"
          placeholder="Es. Lunedì palestra"
          :maxlength="100"
          @keyup.enter="handleCreate"
        />
      </n-form-item>
      <n-space size="small">
        <n-button type="primary" :loading="isLoading" :disabled="!newName.trim()" @click="handleCreate">Crea</n-button>
        <n-button @click="showCreate = false; newName = ''">Annulla</n-button>
      </n-space>
    </n-card>

    <!-- Lista simulazioni -->
    <DailySimulationsList
      v-if="!currentDetail && !showCreate"
      :simulations="simulations"
      :loading="isLoading"
      @detail="handleOpenDetail"
      @clone="handleClone"
      @delete="handleDelete"
    />


    <!-- Dettaglio simulazione -->
    <DailySimulationDetail
      v-if="currentDetail"
      :simulation="currentDetail"
      @close="closeDetail"
      @refresh="handleRefresh"
      @compare="showCompareSelect = true"
    />

    <!-- Selezione seconda simulazione per confronto -->
    <n-card v-if="currentDetail && showCompareSelect" size="small" title="Confronta con...">
      <n-space size="small">
        <n-select
          v-model:value="compareTargetId"
          :options="otherSimulations"
          placeholder="Seleziona simulazione..."
          class="compare-select"
        />
        <n-button
          type="primary"
          :disabled="!compareTargetId"
          @click="handleCompare"
        >Confronta</n-button>
        <n-button @click="showCompareSelect = false; compareTargetId = null">Annulla</n-button>
      </n-space>
    </n-card>

    <!-- Modal confronto -->
    <DailySimulationCompareModal
      :show="showCompareModal"
      :sim1-id="currentDetail?.id ?? ''"
      :sim2-id="compareTargetId ?? ''"
      @close="showCompareModal = false; compareTargetId = null; showCompareSelect = false"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { NButton, NCard, NFormItem, NInput, NSelect, NSpace, useDialog, type SelectOption } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import DailySimulationsList from '@/components/DailySimulations/DailySimulationsList.vue'
import DailySimulationDetail from '@/components/DailySimulations/DailySimulationDetail.vue'
import DailySimulationCompareModal from '@/components/DailySimulations/DailySimulationCompareModal.vue'
import { useDailySimulations } from '@/modules/dailySimulations/composables/useDailySimulations'
import type { DailySimulationListItemDto } from '@/Interfaces/dailySimulations/DailySimulationDto'

const {
  simulations,
  currentDetail,
  isLoading,
  errorMessage,
  loadSimulations,
  loadDetail,
  closeDetail,
  create,
  remove,
  clone
} = useDailySimulations()

const dialog = useDialog()

const showCreate = ref(false)
const newName = ref('')
const showCompareSelect = ref(false)
const compareTargetId = ref<string | null>(null)
const showCompareModal = ref(false)

const otherSimulations = computed<SelectOption[]>(() =>
  simulations.value
    .filter((s) => s.id !== currentDetail.value?.id)
    .map((s) => ({ label: s.name, value: s.id }))
)

onMounted(async () => {
  await loadSimulations()
})

const handleCreate = async () => {
  if (!newName.value.trim()) return
  const id = await create(newName.value)
  if (id) {
    showCreate.value = false
    newName.value = ''
    await loadDetail(id)
  }
}

const handleOpenDetail = async (sim: DailySimulationListItemDto) => {
  await loadDetail(sim.id)
}

const handleRefresh = async () => {
  if (currentDetail.value) await loadDetail(currentDetail.value.id)
}

const handleClone = async (sim: DailySimulationListItemDto) => {
  const id = await clone(sim.id)
  if (id) await loadDetail(id)
}

const handleDelete = (sim: DailySimulationListItemDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare la simulazione "${sim.name}"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => remove(sim.id)
  })
}

const handleCompare = () => {
  if (!compareTargetId.value) return
  showCompareModal.value = true
  showCompareSelect.value = false
}
</script>

<style scoped>
.compare-select {
  width: min(280px, 70vw);
}
</style>
