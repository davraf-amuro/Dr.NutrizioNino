import { apiClient } from '@/core/http/apiClient'
import { ApiError } from '@/core/http/ApiError'
import type { AddProfileEntryRequest, ProfileEntryDto } from '@/Interfaces/userProfile/ProfileEntryDto'
import type { EnergyCardStateDto, EnergyPace } from '@/Interfaces/userProfile/EnergyCardDto'
import type { SciaudoneCardDto } from '@/Interfaces/userProfile/SciaudoneCardDto'

/** Registra una nuova misurazione: il backend calcola le schede se i dati bastano. */
export const addProfileEntry = async (request: AddProfileEntryRequest): Promise<ProfileEntryDto> => {
  const response = await apiClient.post<ProfileEntryDto>('/users/me/profile', request)
  return response.data
}

/** Scheda Sciaudone corrente, null se non ancora calcolabile (404 dal backend). */
export const getSciaudoneCard = async (): Promise<SciaudoneCardDto | null> => {
  try {
    const response = await apiClient.get<SciaudoneCardDto>('/users/me/profile/sciaudone')
    return response.data
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null
    }
    throw error
  }
}

/** Storico delle schede, dalla più recente. */
export const getSciaudoneHistory = async (): Promise<SciaudoneCardDto[]> => {
  const response = await apiClient.get<SciaudoneCardDto[]>('/users/me/profile/sciaudone/history')
  return response.data
}

/** Tutte le misurazioni, dalla più recente. */
export const getProfileHistory = async (): Promise<ProfileEntryDto[]> => {
  const response = await apiClient.get<ProfileEntryDto[]>('/users/me/profile')
  return response.data
}

/** Pesata rapida: il server copia gli altri dati dall'ultima misurazione. */
export const addWeight = async (weightKg: number): Promise<ProfileEntryDto> => {
  const response = await apiClient.post<ProfileEntryDto>('/users/me/profile/weight', { weightKg })
  return response.data
}

export const getEnergyCard = async (): Promise<EnergyCardStateDto> => {
  const response = await apiClient.get<EnergyCardStateDto>('/users/me/profile/energy')
  return response.data
}

/** Ricalcola la scheda sull'ultima misurazione con il ritmo scelto. */
export const setEnergyPace = async (pace: EnergyPace): Promise<EnergyCardStateDto> => {
  const response = await apiClient.put<EnergyCardStateDto>('/users/me/profile/energy/pace', { pace })
  return response.data
}
