import { ref } from 'vue'
import type { Brand } from '@/Interfaces/Brand'
import type { Supermarket } from '@/Interfaces/Supermarket'
import type { Category } from '@/Interfaces/Category'
import type { UnitOfMeasureDto } from '@/Interfaces/UnitOfMeasureDto'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { emptyFoodDashboardFilter, type FoodDashboardFilter } from '@/Interfaces/foods/FoodDashboardFilter'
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
  getFoodsDashboard,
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
  // Filtri della griglia: restano qui perché la lista si smonta durante creazione e modifica
  const filter = ref<FoodDashboardFilter>(emptyFoodDashboardFilter())
  const hasSearched = ref(false)

  const updateLookupsCache = (newBrands: Brand[], newUnits: UnitOfMeasureDto[], newSupermarkets: Supermarket[], newCategories: Category[], newNutrients: Nutrient[]) => {
    brandsCache = [...newBrands]
    unitsCache = [...newUnits]
    supermarketsCache = [...newSupermarkets]
    categoriesCache = [...newCategories]
    nutrientsCache = [...newNutrients]
    lookupsCacheAt = Date.now()
  }

  /** Carica la griglia dal backend con i filtri correnti (niente cache: il risultato dipende dal filtro). */
  const searchFoods = async () => {
    const criteria: FoodDashboardFilter = { ...filter.value }
    const data = await run(() => getFoodsDashboard(criteria))
    if (data) {
      dashboard.value = data
      hasSearched.value = true
    }
  }

  /** Azzera i filtri e svuota la griglia: senza filtro la griglia non si carica. */
  const clearFoodsFilter = () => {
    filter.value = emptyFoodDashboardFilter()
    dashboard.value = []
    hasSearched.value = false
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

    const result = await run(async () => {
      const id = await createFood(updatedFood)
      return getFoodDashboardRow(id)
    })

    if (result) {
      dashboard.value.push(result)
      isCreating.value = false
      selectedFood.value = null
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
    let clonedId: string | null = null
    const result = await run(async () => {
      clonedId = await cloneFoodApi(id)
      return getFoodDashboardRow(clonedId)
    })

    if (result) {
      dashboard.value.push(result)
    }

    return result ? clonedId : null
  }

  const removeFood = async (food: FoodDashboardDto) => {
    const removed = await run(async () => {
      await deleteFood(food.id)
      return food.id
    })

    if (removed) {
      dashboard.value = dashboard.value.filter((item) => item.id !== removed)
    }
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
    hasSearched,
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
