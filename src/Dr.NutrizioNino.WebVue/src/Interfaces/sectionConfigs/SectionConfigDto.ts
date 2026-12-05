export interface SimulationSectionDto {
  id: string
  name: string
  displayOrder: number
  isActive: boolean
  /** Orario di inizio "HH:mm:ss" usato per dedurre la sezione dall'ora del pasto; null = mai dedotta. */
  startTime: string | null
}

export interface SimulationSectionReorderItem {
  id: string
  displayOrder: number
}
