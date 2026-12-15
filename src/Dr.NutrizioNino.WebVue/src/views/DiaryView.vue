<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import { NAlert, NButton, NCard, NEmpty, NSpace, useDialog, useMessage } from 'naive-ui'
import DiaryDaySelector from '@/components/Diary/DiaryDaySelector.vue'
import DiaryEntryForm from '@/components/Diary/DiaryEntryForm.vue'
import DiaryEntryRow from '@/components/Diary/DiaryEntryRow.vue'
import DiaryTotalsPanel from '@/components/Diary/DiaryTotalsPanel.vue'
import DiaryUnresolvedList from '@/components/Diary/DiaryUnresolvedList.vue'
import { todayKey } from '@/core/utils/dayKey'
import { formatAmount } from '@/core/utils/formatMeasure'
import type {
  CreateDiaryEntryRequest,
  DiaryEntryDto,
  UpdateDiaryEntryRequest
} from '@/Interfaces/diary/DiaryDto'
import { useDiary } from '@/modules/diary/composables/useDiary'
import { useDiaryItems } from '@/modules/diary/composables/useDiaryItems'

const dialog = useDialog()
const message = useMessage()
const {
  day,
  unresolved,
  sections,
  groups,
  totalRows,
  isLoading,
  errorMessage,
  loadSections,
  loadDay,
  loadUnresolved,
  setDay,
  shiftDay,
  addEntry,
  editEntry,
  removeEntry,
  reconcile
} = useDiary()
const { items, foodOptions, loadItems } = useDiaryItems()

const handleAdd = async (request: CreateDiaryEntryRequest) => {
  if (await addEntry(request)) message.success('Voce aggiunta.')
}

const handleUpdate = async (entry: DiaryEntryDto, request: UpdateDiaryEntryRequest) => {
  if (await editEntry(entry.id, request)) message.success('Voce aggiornata.')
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
  if (await reconcile(entry.id, foodId)) message.success('Voce associata all\'alimento.')
}

onMounted(async () => {
  await Promise.all([loadSections(), loadItems(), loadDay(), loadUnresolved()])
})
</script>

<template>
  <n-space vertical size="large" class="diary-page">
    <n-card title="Diario" size="large">
      <template #header-extra>
        <router-link :to="{ name: 'diary-analysis' }" custom v-slot="{ navigate }">
          <n-button secondary @click="navigate">Analisi</n-button>
        </router-link>
      </template>
      <n-space vertical size="large">
        <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
          {{ errorMessage }}
        </n-alert>

        <DiaryDaySelector
          :day="day"
          @shift="shiftDay"
          @today="setDay(todayKey())"
          @select="setDay"
        />

        <DiaryTotalsPanel :rows="totalRows" />

        <DiaryUnresolvedList
          v-if="unresolved.length"
          :entries="unresolved"
          :food-options="foodOptions"
          @reconcile="handleReconcile"
        />

        <section v-for="group in groups" :key="group.id ?? 'none'" class="diary-section">
          <h3 class="diary-section__title">{{ group.name }}</h3>
          <DiaryEntryRow
            v-for="entry in group.entries"
            :key="entry.id"
            :entry="entry"
            :items="items"
            @update="handleUpdate"
            @delete="handleDelete"
          />
        </section>

        <n-empty v-if="!groups.length && !isLoading" description="Nessuna voce registrata per questo giorno." />

        <DiaryEntryForm
          :day="day"
          :items="items"
          :sections="sections"
          :is-submitting="isLoading"
          @submit="handleAdd"
        />
      </n-space>
    </n-card>
  </n-space>
</template>

<style scoped>
.diary-page {
  width: 100%;
}

.diary-section__title {
  margin: 0 0 4px;
  font-size: 16px;
}
</style>
