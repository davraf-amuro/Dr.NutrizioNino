<template>
  <n-card v-if="loaded" size="medium">
    <SectionHeader title="Peso" :subtitle="subtitle">
      <template #actions>
        <RouterLink :to="{ path: '/profile', query: { tab: last ? 'progress' : 'nutrition' } }">
          {{ last ? 'Vedi i progressi' : 'Inserisci la prima misurazione' }}
        </RouterLink>
      </template>
    </SectionHeader>
    <QuickWeightForm v-if="last" :last-weight="last.weight" class="weight-card__form" @saved="load" />
  </n-card>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { NCard } from 'naive-ui'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import QuickWeightForm from '@/components/UserProfile/QuickWeightForm.vue'
import type { ProfileEntryDto } from '@/Interfaces/userProfile/ProfileEntryDto'
import { getProfileHistory } from '@/modules/userProfile/api/userProfile.api'
import { TREND_DAYS, buildWeightPoints, formatKg } from '@/modules/userProfile/weightTrend'

const entries = ref<ProfileEntryDto[]>([])
const loaded = ref(false)

const last = computed(() => buildWeightPoints(entries.value).at(-1) ?? null)
const subtitle = computed(() =>
  last.value
    ? `Ultima pesata ${formatKg(last.value.weight)} · media ${TREND_DAYS} giorni ${formatKg(last.value.trend)}`
    : 'Nessuna pesata registrata'
)

// Riquadro accessorio: se il caricamento fallisce resta nascosto e la dashboard funziona
async function load(): Promise<void> {
  try {
    entries.value = await getProfileHistory()
    loaded.value = true
  } catch {
    loaded.value = false
  }
}

onMounted(load)
</script>

<style scoped>
.weight-card__form {
  margin-top: var(--nutri-space-3);
}
</style>
