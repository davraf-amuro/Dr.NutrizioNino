<script setup lang="ts">
import { onMounted } from 'vue'
import { NButton, useDialog } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import UnitsList from '../components/Units/UnitsList.vue'
import UnitDetail from '../components/Units/UnitDetail.vue'
import { useUnits } from '@/modules/units/composables/useUnits'
import type { UnitOfMeasureDto } from '@/Interfaces/UnitOfMeasureDto'

const {
  units,
  isEditing,
  formMode,
  selectedUnit,
  isLoading,
  errorMessage,
  loadUnits,
  startCreateUnit,
  startEditUnit,
  cancelEdit,
  submitUnit,
  removeUnit
} = useUnits()

const dialog = useDialog()

const handleDeleteUnit = (unit: UnitOfMeasureDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare l'unità di misura "${unit.name} (${unit.abbreviation})"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => removeUnit(unit)
  })
}

onMounted(async () => {
  await loadUnits()
})
</script>

<template>
  <div class="page">
    <PageHeader title="Unità di misura" subtitle="Le unità usate per alimenti e nutrienti.">
      <template #actions>
        <n-button
          v-if="!isEditing"
          type="primary"
          @click="startCreateUnit"
          :loading="isLoading"
        >
          Nuova unità di misura
        </n-button>
      </template>
    </PageHeader>

    <ErrorState v-if="errorMessage" :message="errorMessage" />

    <UnitsList
      v-if="!isEditing"
      :units="units"
      @edit="startEditUnit"
      @delete="handleDeleteUnit"
    />

    <UnitDetail
      v-else
      :mode="formMode"
      :unit="selectedUnit"
      :is-submitting="isLoading"
      @save="submitUnit"
      @cancel="cancelEdit"
    />
  </div>
</template>
