<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { NAlert, NButton, NCard, NDatePicker, NSpace, NSpin, useMessage } from 'naive-ui'
import DiaryDayDetail from '@/components/Diary/DiaryDayDetail.vue'
import DiaryDaysList from '@/components/Diary/DiaryDaysList.vue'
import { parseDayKey, toDayKey, todayKey } from '@/core/utils/dayKey'
import { MAX_RANGE_DAYS, useDiaryDays } from '@/modules/diary/composables/useDiaryDays'

const MS_PER_DAY = 86_400_000

const message = useMessage()
const { from, to, sortedDays, target, isLoading, errorMessage, loadDays, setRange } = useDiaryDays()

const currentDay = ref<string | null>(null)
const showNew = ref(false)
const newDay = ref<number>(parseDayKey(todayKey()).getTime())

const rangeValue = (): [number, number] => [
  parseDayKey(from.value).getTime(),
  parseDayKey(to.value).getTime()
]

const handleRange = async (value: [number, number] | null) => {
  if (!value) return
  const [start, end] = value
  if ((end - start) / MS_PER_DAY + 1 > MAX_RANGE_DAYS) {
    message.warning(`L'intervallo può coprire al massimo ${MAX_RANGE_DAYS} giorni.`)
    return
  }
  await setRange(toDayKey(new Date(start)), toDayKey(new Date(end)))
}

const openDay = (day: string) => {
  currentDay.value = day
  showNew.value = false
}

const handleOpenNew = () => {
  if (newDay.value) openDay(toDayKey(new Date(newDay.value)))
}

const handleClose = async () => {
  currentDay.value = null
  await loadDays()
}

onMounted(loadDays)
</script>

<template>
  <n-space vertical size="large" class="diary-page">
    <n-card title="Diario" size="large">
      <template #header-extra>
        <n-space size="small">
          <n-button
            v-if="!currentDay && !showNew"
            type="primary"
            @click="showNew = true"
          >
            Nuova giornata
          </n-button>
          <router-link :to="{ name: 'diary-analysis' }" custom v-slot="{ navigate }">
            <n-button secondary @click="navigate">Analisi</n-button>
          </router-link>
        </n-space>
      </template>

      <n-space vertical size="medium">
        <n-alert v-if="errorMessage && !currentDay" type="error" :show-icon="true" :bordered="false">
          {{ errorMessage }}
        </n-alert>

        <n-space v-if="showNew && !currentDay" size="small" align="center">
          <n-date-picker
            v-model:value="newDay"
            type="date"
            format="dd/MM/yyyy"
            aria-label="Scegli la giornata da aprire"
          />
          <n-button type="primary" :disabled="!newDay" @click="handleOpenNew">Apri</n-button>
          <n-button @click="showNew = false">Annulla</n-button>
        </n-space>

        <template v-if="!currentDay">
          <n-date-picker
            :value="rangeValue()"
            type="daterange"
            format="dd/MM/yyyy"
            :update-value-on-close="true"
            aria-label="Intervallo di giorni da mostrare"
            @update:value="handleRange"
          />
          <DiaryDaysList :days="sortedDays" :target="target" @open="openDay" />
          <n-spin v-if="isLoading" :show="true" />
        </template>

        <DiaryDayDetail v-else :key="currentDay" :initial-day="currentDay" @close="handleClose" />
      </n-space>
    </n-card>
  </n-space>
</template>

<style scoped>
.diary-page {
  width: 100%;
}
</style>
