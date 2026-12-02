import { computed, ref } from 'vue'
import { getOpenCounts } from '@/modules/foodIssues/api/foodIssues.api'

// Stato condiviso a livello modulo: lista alimenti e menu leggono gli stessi contatori
const countsByFood = ref<Record<string, number>>({})

export const useOpenIssueCounts = () => {
  const totalOpen = computed(() =>
    Object.values(countsByFood.value).reduce((sum, count) => sum + count, 0)
  )

  const loadOpenCounts = async (): Promise<void> => {
    try {
      const rows = await getOpenCounts()
      countsByFood.value = Object.fromEntries(rows.map((r) => [r.foodId, r.openCount]))
    } catch {
      // Il badge è accessorio: un errore non deve bloccare la pagina
      countsByFood.value = {}
    }
  }

  return { countsByFood, totalOpen, loadOpenCounts }
}
