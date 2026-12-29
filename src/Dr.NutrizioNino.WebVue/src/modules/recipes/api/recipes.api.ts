import { apiClient } from '@/core/http/apiClient'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { DASHBOARD_PAGE_SIZE, type PagedResult } from '@/Interfaces/PagedResult'
import type { RecipeIngredientDto } from '@/Interfaces/recipes/RecipeIngredientDto'
import type { RecipeDetailDto } from '@/Interfaces/recipes/RecipeDetailDto'
import type { CompareRecipesRequest, RecipeComparisonDto } from '@/Interfaces/recipes/RecipeComparisonDto'

export interface CreateRecipeRequest {
  name: string
  ingredients: RecipeIngredientDto[]
  /** Peso cotto in grammi; null o assente = nessun peso cotto (nel PUT lo rimuove). */
  cookedWeightGrams?: number | null
}

/** Ricette filtrate per nome dal backend; senza nome restituisce tutte le ricette. */
export const getRecipesDashboard = async (name?: string): Promise<FoodDashboardDto[]> => {
  const response = await apiClient.get<FoodDashboardDto[]>('/recipes/dashboard', {
    params: name ? { name } : undefined
  })
  return response.data
}

/** Una pagina delle ricette, filtrata per nome e ordinata per nome dal backend. */
export const getRecipesDashboardPage = async (
  name: string,
  page: number,
  pageSize = DASHBOARD_PAGE_SIZE
): Promise<PagedResult<FoodDashboardDto>> => {
  const response = await apiClient.get<PagedResult<FoodDashboardDto>>('/recipes/dashboard/page', {
    params: { page, pageSize, name: name || undefined }
  })
  return response.data
}

export const createRecipe = async (dto: CreateRecipeRequest): Promise<string> => {
  const response = await apiClient.post<string>('/recipes', dto)
  return response.data
}

export const getRecipe = async (id: string): Promise<RecipeDetailDto> => {
  const response = await apiClient.get<RecipeDetailDto>(`/recipes/${id}`)
  return response.data
}

export const deleteRecipe = async (id: string): Promise<void> => {
  await apiClient.delete(`/recipes/${id}`)
}

export const updateRecipe = async (id: string, dto: CreateRecipeRequest): Promise<RecipeDetailDto> => {
  const response = await apiClient.put<RecipeDetailDto>(`/recipes/${id}`, dto)
  return response.data
}

export const cloneRecipe = async (id: string): Promise<RecipeDetailDto> => {
  const response = await apiClient.post<RecipeDetailDto>(`/recipes/${id}/clone`)
  return response.data
}

export const compareRecipes = async (request: CompareRecipesRequest): Promise<RecipeComparisonDto> => {
  const response = await apiClient.post<RecipeComparisonDto>('/recipes/compare', request)
  return response.data
}
