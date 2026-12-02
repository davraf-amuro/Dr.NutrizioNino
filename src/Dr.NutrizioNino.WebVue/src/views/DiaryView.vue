<script setup lang="ts">
import { onMounted } from 'vue'
import { NAlert, NCard, NEmpty, NSpace, useDialog, useMessage } from 'naive-ui'
import DiaryDaySelector from '@/components/Diary/DiaryDaySelector.vue'
import DiaryEntryForm from '@/components/Diary/DiaryEntryForm.vue'
import DiaryEntryRow from '@/components/Diary/DiaryEntryRow.vue'
import DiaryTotalsPanel from '@/components/Diary/DiaryTotalsPanel.vue'
import DiaryUnresolvedList from '@/components/Diary/DiaryUnresolvedList.vue'
import { todayKey } from '@/core/utils/dayKey'
import type { CreateDiaryEntryRequest, DiaryEntryDto } from '@/Interfaces/diary/DiaryDto'
import { useDiary } from '@/modules/diary/composables/useDiary'
import { useDiaryFoodOptions } from '@/modules/diary/composables/useDiaryFoodOptions'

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
const { options: foodOptions, loadFoods } = useDiaryFoodOptions()

const handleAdd = async (request: CreateDiaryEntryRequest) => {
  if (await addEntry(request)) message.success('Voce aggiunta.')
}

const handleUpdateGrams = async (entry: DiaryEntryDto, grams: number) => {
  if (await editEntry(entry.id, { grams })) message.success('Grammi aggiornati.')
}

const handleDelete = (entry: DiaryEntryDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare "${entry.foodName}" (${entry.grams} g) dal diario?`,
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
  await Promise.all([loadSections(), loadFoods(), loadDay(), loadUnresolved()])
})
</script>

<template>
  <n-space vertical size="large" class="diary-page">
    <n-card title="Diario" size="large">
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
            @update-grams="handleUpdateGrams"
            @delete="handleDelete"
          />
        </section>

        <n-empty v-if="!groups.length && !isLoading" description="Nessuna voce registrata per questo giorno." />

        <DiaryEntryForm
          :day="day"
          :food-options="foodOptions"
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
