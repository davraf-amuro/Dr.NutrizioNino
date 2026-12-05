/** Dispositivo (app Android) dell'utente, senza token. Le date sono UTC (ISO 8601). */
export interface DeviceTokenDto {
  id: string
  name: string
  createdAt: string
  lastUsedAt: string | null
  revokedAt: string | null
}

/** Body di creazione di un dispositivo. */
export interface CreateDeviceTokenRequest {
  name: string
}

/** Token appena generato: `token` è in chiaro solo in questa risposta e non sarà più recuperabile. */
export interface DeviceTokenCreatedDto {
  id: string
  name: string
  token: string
  createdAt: string
}
