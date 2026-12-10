import { ref } from 'vue'
import { ApiError } from '@/core/http/ApiError'
import type {
  MeasureSourceType,
  PortionMeasureDto,
  PortionMeasureRequest
} from '@/Interfaces/measures/PortionMeasureDto'
import {
  createMeasure,
  deleteMeasure,
  getMeasures,
  updateMeasure
} from '@/modules/measures/api/measures.api'

const fallbackMessage = 'Operazione sulle misure non riuscita.'

// Il server spiega l'errore (nome duplicato, grammi fuori limite, non proprietario): lo mostriamo così com'è
const toMessage = (error: unknown): string => {
  if (error instanceof ApiError && error.message) return error.message
  return error instanceof Error ? error.message : fallbackMessage
}

export const useMeasures = () => {
  const measures = ref<PortionMeasureDto[]>([])
  const isLoading = ref(false)
  const errorMessage = ref<string | null>(null)

  const run = async <T>(operation: () => Promise<T>): Promise<T | null> => {
    isLoading.value = true
    errorMessage.value = null
    try {
      return await operation()
    } catch (error) {
      errorMessage.value = toMessage(error)
      return null
    } finally {
      isLoading.value = false
    }
  }

  const sortMeasures = () => {
    measures.value = [...measures.value].sort(
      (a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name, 'it')
    )
  }

  const load = async (sourceType: MeasureSourceType, sourceId: string) => {
    const result = await run(() => getMeasures(sourceType, sourceId))
    if (result) {
      measures.value = result
      sortMeasures()
    }
  }

  const add = async (
    sourceType: MeasureSourceType,
    sourceId: string,
    request: PortionMeasureRequest
  ): Promise<boolean> => {
    const created = await run(() => createMeasure(sourceType, sourceId, request))
    if (!created) return false
    measures.value = [...measures.value, created]
    sortMeasures()
    return true
  }

  const edit = async (id: string, request: PortionMeasureRequest): Promise<boolean> => {
    const updated = await run(() => updateMeasure(id, request))
    if (!updated) return false
    measures.value = measures.value.map((m) => (m.id === id ? updated : m))
    sortMeasures()
    return true
  }

  const remove = async (id: string): Promise<boolean> => {
    const done = await run(async () => {
      await deleteMeasure(id)
      return true
    })
    if (!done) return false
    measures.value = measures.value.filter((m) => m.id !== id)
    return true
  }

  return { measures, isLoading, errorMessage, load, add, edit, remove }
}
