<script setup lang="ts">
import { h, nextTick, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { NAlert, NButton, NCard, NSpace, useDialog, useMessage } from 'naive-ui'
import foodList from '../components/Foods/FoodsList.vue'
import foodDetail from '../components/Foods/FoodDetail.vue'
import FoodCompareModal from '../components/Foods/FoodCompareModal.vue'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useOpenIssueCounts } from '@/modules/foodIssues/composables/useOpenIssueCounts'
import { useFoods } from '@/modules/foods/composables/useFoods'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'

const {
  dashboard,
  selectedFood,
  brands,
  unitsOfMeasures,
  supermarkets,
  categories,
  nutrients,
  isCreating,
  formMode,
  isLoading,
  errorMessage,
  filter,
  isFiltered,
  page,
  totalCount,
  loadFoodsPage,
  searchFoods,
  clearFoodsFilter,
  loadLookups,
  startCreateFood,
  cloneFood,
  startEditFood,
  completeCreateFood,
  cancelCreateFood,
  removeFood,
  addBrandLookup,
  addUnitLookup,
  addSupermarketLookup,
  addCategoryLookup,
  addNutrientLookup
} = useFoods()

const route = useRoute()
const router = useRouter()
const { countsByFood, loadOpenCounts } = useOpenIssueCounts()
const { isAdmin } = useAuth()
const dialog = useDialog()
const message = useMessage()

const compareShow = ref(false)
const compareFoods = ref<FoodDashboardDto[]>([])
const highlightedFoodId = ref<string | null>(null)

const handleCompare = (foods: FoodDashboardDto[]) => {
  compareFoods.value = foods
  compareShow.value = true
}

const handleDeleteFood = (food: FoodDashboardDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare l'alimento "${food.name}"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => removeFood(food)
  })
}

const handleCloneFood = async (id: string) => {
  try {
    const clonedId = await cloneFood(id)
    if (!clonedId) return

    // Scroll alla riga clonata + highlight
    await nextTick()
    highlightedFoodId.value = clonedId
    document.querySelector(`tr[data-food-id="${clonedId}"]`)
      ?.scrollIntoView({ behavior: 'smooth', block: 'center' })

    // Rimuove highlight dopo l'animazione
    setTimeout(() => { highlightedFoodId.value = null }, 2600)

    // Toast con link "Modifica" opzionale
    message.success(
      () => h(NSpace, { size: 'small', align: 'center', style: 'display:inline-flex' }, {
        default: () => [
          'Alimento clonato —',
          h(NButton, {
            text: true, type: 'primary', size: 'small',
            onClick: () => startEditFood(clonedId)
          }, { default: () => 'Modifica' })
        ]
      }),
      { duration: 4000 }
    )
  } catch {
    message.error('Errore durante la clonazione')
  }
}

onMounted(async () => {
  // Prima pagina della griglia (paginata dal backend) e lookup dei filtri
  await Promise.all([loadFoodsPage(1), loadLookups(), isAdmin.value ? loadOpenCounts() : null])

  // Link da altre pagine (es. Problemi): /foods?edit=<id> apre il dettaglio dell'alimento
  const editId = route.query.edit
  if (typeof editId === 'string' && editId) {
    await router.replace({ path: route.path, query: {} })
    await startEditFood(editId)
  }
})
</script>

<template>
  <n-space vertical size="large" class="foods-page">
    <n-card title="Alimenti" size="large">
      <template #header-extra>
        <n-button
          v-if="!isCreating"
          type="primary"
          @click="startCreateFood"
          :loading="isLoading"
        >
          Nuovo alimento
        </n-button>
      </template>

      <n-space vertical size="medium">
        <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
          {{ errorMessage }}
        </n-alert>

        <foodList
          v-if="!isCreating"
          v-model:filter="filter"
          :foods="dashboard"
          :brands="brands"
          :categories="categories"
          :supermarkets="supermarkets"
          :page="page"
          :item-count="totalCount"
          :is-filtered="isFiltered"
          :is-loading="isLoading"
          :highlight-id="highlightedFoodId"
          :issue-counts="countsByFood"
          @edit="(food) => startEditFood(food.id)"
          @delete="handleDeleteFood"
          @compare="handleCompare"
          @clone="handleCloneFood"
          @search="searchFoods"
          @clear="clearFoodsFilter"
          @update:page="loadFoodsPage"
        />

        <foodDetail
          v-if="isCreating && selectedFood"
          @cancel="cancelCreateFood"
          @complete="completeCreateFood"
          @brand-created="addBrandLookup"
          @unit-created="addUnitLookup"
          @supermarket-created="addSupermarketLookup"
          @category-created="addCategoryLookup"
          @nutrient-created="addNutrientLookup"
          @use-existing="(id) => { cancelCreateFood(); startEditFood(id) }"
          :food="selectedFood"
          :mode="formMode"
          :brands="brands"
          :units-of-measures="unitsOfMeasures"
          :supermarkets="supermarkets"
          :categories="categories"
          :available-nutrients="nutrients"
          :is-submitting="isLoading"
        />
      </n-space>
    </n-card>
  </n-space>

  <FoodCompareModal
    :show="compareShow"
    :foods="compareFoods"
    @close="compareShow = false"
  />
</template>

<style scoped>
.foods-page {
  width: 100%;
}
</style>
