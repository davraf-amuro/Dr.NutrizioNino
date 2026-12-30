import { apiClient } from '@/core/http/apiClient'
import { ApiError } from '@/core/http/ApiError'
import type { NutritionalTargetDto, SetNutritionalTargetRequest } from '@/Interfaces/nutritionalTarget/NutritionalTargetDto'

// null se l'utente non ha ancora impostato un obiettivo (404 dal backend)
export const getMyNutritionalTarget = async (): Promise<NutritionalTargetDto | null> => {
  try {
    const response = await apiClient.get<NutritionalTargetDto>('/users/me/nutritional-target')
    return response.data
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null
    }
    throw error
  }
}

export const setMyNutritionalTarget = async (request: SetNutritionalTargetRequest): Promise<NutritionalTargetDto> => {
  const response = await apiClient.put<NutritionalTargetDto>('/users/me/nutritional-target', request)
  return response.data
}

// Copia nell'obiettivo l'ultima scheda Sciaudone: i valori li legge il server. null se non c'è una scheda (404)
export const applyMyNutritionalTargetFromCard = async (): Promise<NutritionalTargetDto | null> => {
  try {
    const response = await apiClient.post<NutritionalTargetDto>('/users/me/nutritional-target/from-card')
    return response.data
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null
    }
    throw error
  }
}

// Copia nell'obiettivo di oggi l'ultima scheda energetica: i valori li legge il server
export const applyMyNutritionalTargetFromEnergyCard = async (): Promise<NutritionalTargetDto> => {
  const response = await apiClient.post<NutritionalTargetDto>('/users/me/nutritional-target/from-energy-card')
  return response.data
}
