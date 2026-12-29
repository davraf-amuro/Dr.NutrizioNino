import { computed, ref } from 'vue'
import type { Brand } from '@/Interfaces/Brand'
import type { Supermarket } from '@/Interfaces/Supermarket'
import type { Category } from '@/Interfaces/Category'
import type { UnitOfMeasureDto } from '@/Interfaces/UnitOfMeasureDto'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { emptyFoodDashboardFilter, hasFoodDashboardCriteria, type FoodDashboardFilter } from '@/Interfaces/foods/FoodDashboardFilter'
import type { FoodDto } from '@/Interfaces/foods/FoodDto'
import type { Nutrient } from '@/Interfaces/Nutrients/Nutrient'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { getBrands } from '@/modules/brands/api/brands.api'
import { getSupermarkets } from '@/modules/supermarkets/api/supermarkets.api'
import { getCategories } from '@/modules/categories/api/categories.api'
import {
  cloneFood as cloneFoodApi,
  createFood,
  deleteFood,
  getFoodById,
  getFoodDashboardRow,
  getFoodsDashboardPage,
  getNewFood,
  updateFood
} from '@/modules/foods/api/foods.api'
import { getUnitsOfMeasures } from '@/modules/units/api/units.api'
import { getNutrients } from '@/modules/nutrients/api/nutrients.api'

const cacheTtlMs = 60_000
let brandsCache: Brand[] | null = null
let unitsCache: UnitOfMeasureDto[] | null = null
let supermarketsCache: Supermarket[] | null = null
let categoriesCache: Category[] | null = null
let nutrientsCache: Nutrient[] | null = null
let lookupsCacheAt = 0
type FoodFormMode = 'create' | 'edit'

export const useFoods = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const dashboard = ref<FoodDashboardDto[]>([])
  const selectedFood = ref<FoodDto | null>(null)
  const brands = ref<Brand[]>([])
  const unitsOfMeasures = ref<UnitOfMeasureDto[]>([])
  const supermarkets = ref<Supermarket[]>([])
  const categories = ref<Category[]>([])
  const nutrients = ref<Nutrient[]>([])
  const isCreating = ref(false)
  const formMode = ref<FoodFormMode>('create')
  // Filtri in modifica nella barra e filtri applicati alla griglia: restano qui perché la lista si smonta durante creazione e modifica
  const filter = ref<FoodDashboardFilter>(emptyFoodDashboardFilter())
  const appliedFilter = ref<FoodDashboardFilter>(emptyFoodDashboardFilter())
  const page = ref(1)
  const totalCount = ref(0)
  const isFiltered = computed(() => hasFoodDashboardCriteria(appliedFilter.value))
  // Numero della richiesta più recente: una risposta più vecchia arrivata dopo viene scartata
  let pageSequence = 0

  const updateLookupsCache = (newBrands: Brand[], newUnits: UnitOfMeasureDto[], newSupermarkets: Supermarket[], newCategories: Category[], newNutrients: Nutrient[]) => {
    brandsCache = [...newBrands]
    unitsCache = [...newUnits]
    supermarketsCache = [...newSupermarkets]
    categoriesCache = [...newCategories]
    nutrientsCache = [...newNutrients]
    lookupsCacheAt = Date.now()
  }

  /** Carica una pagina della griglia con i filtri applicati; pagina oltre la fine (es. dopo un'eliminazione) → ultima pagina. */
  const loadFoodsPage = async (targetPage = page.value) => {
    const sequence = ++pageSequence
    const data = await run(() => getFoodsDashboardPage(appliedFilter.value, targetPage))
    if (!data || sequence !== pageSequence) return

    const lastPage = Math.max(1, Math.ceil(data.totalCount / data.pageSize))
    if (data.items.length === 0 && targetPage > lastPage) {
      await loadFoodsPage(lastPage)
      return
    }

    dashboard.value = data.items
    totalCount.value = data.totalCount
    page.value = data.page
  }

  /** Applica i filtri della barra e riparte dalla prima pagina. */
  const searchFoods = async () => {
    appliedFilter.value = { ...filter.value }
    await loadFoodsPage(1)
  }

  /** Azzera i filtri e ricarica tutti gli alimenti dalla prima pagina. */
  const clearFoodsFilter = async () => {
    filter.value = emptyFoodDashboardFilter()
    appliedFilter.value = emptyFoodDashboardFilter()
    await loadFoodsPage(1)
  }

  const loadLookups = async (force = false) => {
    const hasValidCache = !force && brandsCache && unitsCache && supermarketsCache && categoriesCache && nutrientsCache && Date.now() - lookupsCacheAt < cacheTtlMs
    if (hasValidCache && brandsCache && unitsCache && supermarketsCache && categoriesCache && nutrientsCache) {
      brands.value = [...brandsCache]
      unitsOfMeasures.value = [...unitsCache]
      supermarkets.value = [...supermarketsCache]
      categories.value = [...categoriesCache]
      nutrients.value = [...nutrientsCache]
      return
    }

    const [brandsData, unitsData, supermarketsData, categoriesData, nutrientsData] = await Promise.all([
      run(() => getBrands()),
      run(() => getUnitsOfMeasures()),
      run(() => getSupermarkets()),
      run(() => getCategories()),
      run(() => getNutrients())
    ])

    if (brandsData) brands.value = brandsData
    if (unitsData) unitsOfMeasures.value = unitsData
    if (supermarketsData) supermarkets.value = supermarketsData
    if (categoriesData) categories.value = categoriesData
    if (nutrientsData) nutrients.value = nutrientsData

    if (brandsData && unitsData && supermarketsData && categoriesData && nutrientsData) {
      updateLookupsCache(brandsData, unitsData, supermarketsData, categoriesData, nutrientsData)
    }
  }

  const startCreateFood = async () => {
    formMode.value = 'create'

    const result = await run(async () => {
      if (!brands.value.length || !unitsOfMeasures.value.length) {
        await loadLookups()
      }

      return getNewFood()
    })

    if (result) {
      selectedFood.value = result
      isCreating.value = true
    }
  }

  const startEditFood = async (foodId: string) => {
    formMode.value = 'edit'

    const result = await run(async () => {
      if (!brands.value.length || !unitsOfMeasures.value.length) {
        await loadLookups()
      }

      return getFoodById(foodId)
    })

    if (result) {
      selectedFood.value = result
      isCreating.value = true
    }
  }

  const completeCreateFood = async (updatedFood: FoodDto) => {
    if (formMode.value === 'edit') {
      const result = await run(async () => {
        await updateFood(updatedFood)
        return getFoodDashboardRow(updatedFood.id)
      })

      if (result) {
        const index = dashboard.value.findIndex((food) => food.id === result.id)
        if (index >= 0) {
          dashboard.value[index] = result
        }

        isCreating.value = false
        selectedFood.value = null
      }

      return
    }

    const createdId = await run(() => createFood(updatedFood))

    if (createdId) {
      isCreating.value = false
      selectedFood.value = null
      // Con la paginazione il nuovo alimento sta dove lo mette l'ordine per nome: si ricarica la pagina corrente
      await loadFoodsPage()
    }
  }

  const cancelCreateFood = () => {
    isCreating.value = false
    selectedFood.value = null
  }

  const addBrandLookup = (brand: Brand) => {
    brands.value.push(brand)
    if (brandsCache) brandsCache.push(brand)
  }

  const addUnitLookup = (unit: UnitOfMeasureDto) => {
    unitsOfMeasures.value.push(unit)
    if (unitsCache) unitsCache.push(unit)
  }

  const addSupermarketLookup = (supermarket: Supermarket) => {
    supermarkets.value.push(supermarket)
    if (supermarketsCache) supermarketsCache.push(supermarket)
  }

  const addCategoryLookup = (category: Category) => {
    categories.value.push(category)
    if (categoriesCache) categoriesCache.push(category)
  }

  const addNutrientLookup = (nutrient: Nutrient) => {
    nutrients.value.push(nutrient)
    if (nutrientsCache) nutrientsCache.push(nutrient)
  }

  const cloneFood = async (id: string): Promise<string | null> => {
    const clonedId = await run(() => cloneFoodApi(id))
    if (clonedId) await loadFoodsPage()

    return clonedId ?? null
  }

  const removeFood = async (food: FoodDashboardDto) => {
    const removed = await run(async () => {
      await deleteFood(food.id)
      return food.id
    })

    if (removed) await loadFoodsPage()
  }

  return {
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
  }
}
