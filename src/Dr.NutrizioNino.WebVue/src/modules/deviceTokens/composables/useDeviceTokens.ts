import { ref } from 'vue'
import { useAsyncState } from '@/core/composables/useAsyncState'
import type { DeviceTokenCreatedDto, DeviceTokenDto } from '@/Interfaces/deviceTokens/DeviceTokenDto'
import {
  createDeviceToken,
  getDeviceTokens,
  revokeDeviceToken
} from '@/modules/deviceTokens/api/deviceTokens.api'

/** Stato e azioni dei dispositivi dell'utente (sezione "Dispositivi" del profilo). */
export const useDeviceTokens = () => {
  const { isLoading, errorMessage, run } = useAsyncState()
  const devices = ref<DeviceTokenDto[]>([])

  const load = async (): Promise<void> => {
    const result = await run(() => getDeviceTokens())
    if (result) devices.value = result
  }

  /** Crea il dispositivo e restituisce il token in chiaro, da mostrare una sola volta; null se fallisce. */
  const add = async (name: string): Promise<DeviceTokenCreatedDto | null> => {
    const created = await run(() => createDeviceToken({ name: name.trim() }))
    if (created) await load()
    return created
  }

  /** Revoca il dispositivo; true se riuscito. */
  const revoke = async (id: string): Promise<boolean> => {
    const done = await run(async () => {
      await revokeDeviceToken(id)
      return true
    })
    if (done) await load()
    return done === true
  }

  return { devices, isLoading, errorMessage, load, add, revoke }
}
