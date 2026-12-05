import { apiClient } from '@/core/http/apiClient'
import type {
  CreateDeviceTokenRequest,
  DeviceTokenCreatedDto,
  DeviceTokenDto
} from '@/Interfaces/deviceTokens/DeviceTokenDto'

/** Dispositivi dell'utente (anche revocati), dal più recente. */
export const getDeviceTokens = async (): Promise<DeviceTokenDto[]> => {
  const response = await apiClient.get<DeviceTokenDto[]>('/device-tokens')
  return response.data
}

/** Genera il token di un nuovo dispositivo: il valore in chiaro compare solo nella risposta. */
export const createDeviceToken = async (
  request: CreateDeviceTokenRequest
): Promise<DeviceTokenCreatedDto> => {
  const response = await apiClient.post<DeviceTokenCreatedDto>('/device-tokens', request)
  return response.data
}

/** Revoca il token di un dispositivo dell'utente. */
export const revokeDeviceToken = async (id: string): Promise<void> => {
  await apiClient.delete(`/device-tokens/${id}`)
}
