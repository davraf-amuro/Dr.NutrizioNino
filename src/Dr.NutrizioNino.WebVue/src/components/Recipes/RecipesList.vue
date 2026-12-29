<template>
  <div class="recipe-list">
    <n-input
      v-model:value="query"
      :placeholder="`Cerca per nome (almeno ${MIN_SEARCH_LENGTH} caratteri)...`"
      clearable
      :input-props="{ 'aria-label': 'Cerca per nome' }"
      class="recipe-list__search"
    />

    <n-spin :show="!!isLoading">
      <EmptyState v-if="!recipes.length && !isLoading" icon="recipe" :title="emptyText" />
      <ul v-else class="recipe-list__grid" aria-label="Lista ricette">
        <li v-for="recipe in recipes" :key="recipe.id" class="recipe-card">
          <div class="recipe-card__head">
            <span class="recipe-card__icon"><AppIcon name="recipe" :size="22" /></span>
            <h2 class="recipe-card__name">{{ recipe.name }}</h2>
            <OwnerMark v-if="recipe.isOwner" :is-owner="true" />
          </div>
          <p class="recipe-card__energy num">
            <span class="recipe-card__kcal">{{ formatNumber(recipe.calorie) }}</span> kcal
            <span class="recipe-card__quantity">per {{ recipe.quantity }} {{ recipe.abbreviation ?? 'g' }}</span>
          </p>
          <div class="recipe-card__actions">
            <n-button size="small" type="primary" secondary @click="emit('detail', recipe)">Dettaglio</n-button>
            <n-button v-if="recipe.isOwner" size="small" @click="emit('edit', recipe)">Modifica</n-button>
            <n-button size="small" @click="emit('clone', recipe)">Clona</n-button>
            <n-button size="small" type="error" tertiary @click="emit('delete', recipe)">Elimina</n-button>
          </div>
        </li>
      </ul>
    </n-spin>

    <div v-if="itemCount > 0" class="recipe-list__footer">
      <span class="recipe-list__count">{{ itemCount }} ricette</span>
      <n-pagination
        :page="page"
        :page-size="DASHBOARD_PAGE_SIZE"
        :item-count="itemCount"
        :page-slot="7"
        @update:page="(p: number) => emit('update:page', p)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, watch } from 'vue'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { NButton, NInput, NPagination, NSpin } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'
import EmptyState from '@/components/shared/EmptyState.vue'
import OwnerMark from '@/components/shared/OwnerMark.vue'
import { formatNumber } from '@/modules/diary/diaryAnalysis'
import { DASHBOARD_PAGE_SIZE } from '@/Interfaces/PagedResult'

/** Caratteri minimi del nome prima di interrogare il backend. */
const MIN_SEARCH_LENGTH = 3
/** Attesa dopo l'ultima battuta prima di cercare, in millisecondi. */
const SEARCH_DEBOUNCE_MS = 500

const props = defineProps<{
  recipes: FoodDashboardDto[]
  /** Pagina corrente (da 1) e totale delle ricette filtrate: la paginazione la fa il backend. */
  page: number
  itemCount: number
  isLoading?: boolean
}>()
const emit = defineEmits<{
  delete: [recipe: FoodDashboardDto]
  detail: [recipe: FoodDashboardDto]
  edit: [recipe: FoodDashboardDto]
  clone: [recipe: FoodDashboardDto]
  /** Nome da applicare: '' = tutte le ricette. */
  search: [name: string]
  'update:page': [page: number]
}>()

// Il testo vive nel composable: la lista si smonta durante creazione, modifica e dettaglio
const query = defineModel<string>('query', { required: true })

const trimmedQuery = computed(() => (query.value ?? '').trim())
// Sotto i caratteri minimi il testo non filtra: la griglia mostra tutte le ricette
const effectiveName = computed(() => (trimmedQuery.value.length >= MIN_SEARCH_LENGTH ? trimmedQuery.value : ''))

const emptyText = computed(() =>
  effectiveName.value ? 'Nessuna ricetta corrisponde alla ricerca.' : 'Nessuna ricetta.'
)

let debounceTimer: ReturnType<typeof setTimeout> | null = null

// Il computed cambia solo quando cambia il filtro effettivo: scrivere 1-2 caratteri non rilancia la ricerca
watch(effectiveName, (name) => {
  if (debounceTimer) clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => emit('search', name), SEARCH_DEBOUNCE_MS)
})

onBeforeUnmount(() => {
  if (debounceTimer) clearTimeout(debounceTimer)
})
</script>

<style scoped>
.recipe-list {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-4);
}

.recipe-list__search {
  max-width: 480px;
}

.recipe-list__grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(300px, 100%), 1fr));
  gap: var(--nutri-space-3);
  min-height: 80px;
  padding: 0;
  list-style: none;
}

.recipe-card {
  display: flex;
  flex-direction: column;
  gap: var(--nutri-space-3);
  padding: var(--nutri-space-3);
  border: 1px solid var(--c-panel-line);
  border-radius: var(--nutri-radius-card);
  background: var(--c-surface);
  box-shadow: var(--nutri-shadow);
}

.recipe-card__head {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-3);
}

.recipe-card__icon {
  display: grid;
  flex-shrink: 0;
  place-items: center;
  width: 40px;
  height: 40px;
  border-radius: var(--nutri-radius-control);
  background: var(--c-nutri-hover);
  color: var(--c-ink-muted);
}

.recipe-card__name {
  flex: 1;
  min-width: 0;
  font-size: 16px;
  font-weight: 600;
  line-height: 1.35;
  overflow-wrap: anywhere;
}

.recipe-card__energy {
  color: var(--c-ink-muted);
  font-size: 14px;
}

.recipe-card__kcal {
  color: var(--c-nutri-energy);
  font-size: 28px;
  font-weight: 650;
  line-height: 1.2;
}

.recipe-card__actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nutri-space-2);
  margin-top: auto;
  padding-top: var(--nutri-space-3);
  border-top: 1px solid var(--c-panel-line);
}

.recipe-list__footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: var(--nutri-space-3);
}

.recipe-list__count {
  color: var(--c-ink-muted);
  font-size: 14px;
}
</style>
