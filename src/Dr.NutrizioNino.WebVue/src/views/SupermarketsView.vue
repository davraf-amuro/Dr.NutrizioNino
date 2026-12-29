<script setup lang="ts">
import { onMounted } from 'vue'
import { NButton, useDialog, useMessage } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import SupermarketsList from '@/components/Supermarkets/SupermarketsList.vue'
import SupermarketDetail from '@/components/Supermarkets/SupermarketDetail.vue'
import { useSupermarkets } from '@/modules/supermarkets/composables/useSupermarkets'
import { isSupermarketInUse } from '@/modules/supermarkets/api/supermarkets.api'
import type { Supermarket } from '@/Interfaces/Supermarket'

const {
  supermarkets,
  isCreating,
  formMode,
  selectedSupermarket,
  isLoading,
  errorMessage,
  loadSupermarkets,
  startCreateSupermarket,
  startEditSupermarket,
  cancelCreateSupermarket,
  submitSupermarket,
  removeSupermarket
} = useSupermarkets()

const message = useMessage()
const dialog = useDialog()

const handleDeleteSupermarket = async (supermarket: Supermarket) => {
  const inUse = await isSupermarketInUse(supermarket.id)
  if (inUse) {
    message.warning(`Il supermercato "${supermarket.name}" è collegato a uno o più alimenti e non può essere eliminato.`)
    return
  }

  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare il supermercato "${supermarket.name}"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => removeSupermarket(supermarket)
  })
}

onMounted(async () => {
  await loadSupermarkets()
})
</script>

<template>
  <div class="page">
    <PageHeader title="Supermercati" subtitle="I negozi in cui si trovano gli alimenti.">
      <template #actions>
        <n-button
          v-if="!isCreating"
          type="primary"
          @click="startCreateSupermarket"
          :loading="isLoading"
        >
          Nuovo supermercato
        </n-button>
      </template>
    </PageHeader>

    <ErrorState v-if="errorMessage" :message="errorMessage" />

    <SupermarketsList
      v-if="!isCreating"
      :supermarkets="supermarkets"
      @edit="startEditSupermarket"
      @delete="handleDeleteSupermarket"
    />

    <SupermarketDetail
      v-else
      :mode="formMode"
      :supermarket="selectedSupermarket"
      :is-submitting="isLoading"
      @save="submitSupermarket"
      @cancel="cancelCreateSupermarket"
    />
  </div>
</template>
