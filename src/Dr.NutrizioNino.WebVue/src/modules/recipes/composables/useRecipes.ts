import { ref } from 'vue'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import type { RecipeDetailDto } from '@/Interfaces/recipes/RecipeDetailDto'
import { useAsyncState } from '@/core/composables/useAsyncState'
import { cloneRecipe, createRecipe, deleteRecipe, getRecipe, getRecipesDashboardPage, updateRecipe, type CreateRecipeRequest } from '@/modules/recipes/api/recipes.api'
import { getFoodsDashboard } from '@/modules/foods/api/foods.api'

const cacheTtlMs = 60_000
let foodsCache: FoodDashboardDto[] | null = null
let foodsCacheAt = 0

export const useRecipes = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const recipes = ref<FoodDashboardDto[]>([])
  const availableFoods = ref<FoodDashboardDto[]>([])
  const isCreating = ref(false)
  const recipeDetail = ref<RecipeDetailDto | null>(null)
  const editingRecipe = ref<RecipeDetailDto | null>(null)
  // Testo cercato: resta qui perché la lista si smonta durante creazione, modifica e dettaglio
  const searchQuery = ref('')
  // Nome applicato alla griglia ('' = tutte le ricette), pagina corrente e totale filtrato
  const appliedName = ref('')
  const page = ref(1)
  const totalCount = ref(0)
  // Numero della richiesta più recente: una risposta più vecchia arrivata dopo viene scartata
  let pageSequence = 0

  /** Carica una pagina delle ricette con il nome applicato; pagina oltre la fine (es. dopo un'eliminazione) → ultima pagina. */
  const loadRecipesPage = async (targetPage = page.value) => {
    const sequence = ++pageSequence
    const data = await run(() => getRecipesDashboardPage(appliedName.value, targetPage))
    if (!data || sequence !== pageSequence) return

    const lastPage = Math.max(1, Math.ceil(data.totalCount / data.pageSize))
    if (data.items.length === 0 && targetPage > lastPage) {
      await loadRecipesPage(lastPage)
      return
    }

    recipes.value = data.items
    totalCount.value = data.totalCount
    page.value = data.page
  }

  /** Applica il nome ('' = tutte le ricette) e riparte dalla prima pagina. */
  const searchRecipes = async (name: string) => {
    appliedName.value = name
    await loadRecipesPage(1)
  }

  /** Ricarica la pagina corrente dopo una creazione, modifica o clonazione. */
  const refreshRecipes = async () => {
    await loadRecipesPage()
  }

  const loadAvailableFoods = async (force = false) => {
    const hasValidCache = !force && foodsCache && Date.now() - foodsCacheAt < cacheTtlMs
    if (hasValidCache && foodsCache) {
      availableFoods.value = [...foodsCache]
      return
    }
    const data = await run(() => getFoodsDashboard())
    if (data) {
      availableFoods.value = data
      foodsCache = [...data]
      foodsCacheAt = Date.now()
    }
  }

  const startCreate = () => {
    isCreating.value = true
  }

  const cancelCreate = () => {
    isCreating.value = false
  }

  const viewRecipe = async (recipe: FoodDashboardDto) => {
    const data = await run(() => getRecipe(recipe.id))
    if (data) recipeDetail.value = data
  }

  const closeDetail = () => {
    recipeDetail.value = null
  }

  const completeRecipe = async (dto: CreateRecipeRequest) => {
    const result = await run(() => createRecipe(dto))
    if (result) {
      isCreating.value = false
      await refreshRecipes()
    }
  }

  const startEdit = async (recipe: FoodDashboardDto) => {
    const data = await run(() => getRecipe(recipe.id))
    if (data) editingRecipe.value = data
  }

  const cancelEdit = () => {
    editingRecipe.value = null
  }

  /** Salva la modifica; restituisce true se riuscita. */
  const saveEdit = async (dto: CreateRecipeRequest): Promise<boolean> => {
    const current = editingRecipe.value
    if (!current) return false
    const result = await run(() => updateRecipe(current.id, dto))
    if (!result) return false
    editingRecipe.value = null
    await refreshRecipes()
    return true
  }

  /** Clona la ricetta e apre la copia in modifica; restituisce la copia o null. */
  const duplicateRecipe = async (recipe: FoodDashboardDto): Promise<RecipeDetailDto | null> => {
    const copy = await run(() => cloneRecipe(recipe.id))
    if (!copy) return null
    await refreshRecipes()
    editingRecipe.value = copy
    return copy
  }

  const removeRecipe = async (recipe: FoodDashboardDto) => {
    const removed = await run(async () => {
      await deleteRecipe(recipe.id)
      return recipe.id
    })
    if (removed) await loadRecipesPage()
  }

  return {
    recipes,
    availableFoods,
    isCreating,
    recipeDetail,
    editingRecipe,
    isLoading,
    errorMessage,
    searchQuery,
    page,
    totalCount,
    loadRecipesPage,
    searchRecipes,
    loadAvailableFoods,
    startCreate,
    cancelCreate,
    completeRecipe,
    removeRecipe,
    startEdit,
    cancelEdit,
    saveEdit,
    duplicateRecipe,
    viewRecipe,
    closeDetail
  }
}
