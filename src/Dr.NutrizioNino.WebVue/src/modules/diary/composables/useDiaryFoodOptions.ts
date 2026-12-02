import type { SelectOption } from 'naive-ui'
import { computed, ref } from 'vue'
import { getFoodsDashboard } from '@/modules/foods/api/foods.api'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'

export interface FoodOption extends SelectOption {
  label: string
  value: string
}

// Elenco alimenti per la scelta nel diario: l'endpoint dashboard restituisce già quelli visibili all'utente
export const useDiaryFoodOptions = () => {
  const foods = ref<FoodDashboardDto[]>([])
  const isLoaded = ref(false)

  const loadFoods = async () => {
    if (isLoaded.value) return
    try {
      foods.value = await getFoodsDashboard()
      isLoaded.value = true
    } catch {
      foods.value = []
    }
  }

  const options = computed<FoodOption[]>(() =>
    foods.value
      .map((f) => ({
        label: f.brandDescription ? `${f.name} — ${f.brandDescription}` : f.name,
        value: f.id
      }))
      .sort((a, b) => a.label.localeCompare(b.label, 'it'))
  )

  return { options, loadFoods }
}
