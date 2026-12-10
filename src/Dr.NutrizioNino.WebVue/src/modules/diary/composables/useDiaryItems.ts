import type { SelectOption } from 'naive-ui'
import { computed, ref } from 'vue'
import type { DiaryItemDto } from '@/Interfaces/diary/DiaryItemDto'
import { getDiaryItems } from '@/modules/diary/api/diaryItems.api'

export interface FoodOption extends SelectOption {
  label: string
  value: string
}

export const itemKey = (type: DiaryItemDto['type'], id: string): string => `${type}:${id}`

// Alimenti e ricette selezionabili nel diario, con misure e ultima misura usata
export const useDiaryItems = () => {
  const items = ref<DiaryItemDto[]>([])
  const isLoaded = ref(false)

  const loadItems = async () => {
    if (isLoaded.value) return
    try {
      items.value = await getDiaryItems()
      isLoaded.value = true
    } catch {
      items.value = []
    }
  }

  // Solo alimenti: la riconciliazione delle voci provvisorie associa un alimento
  const foodOptions = computed<FoodOption[]>(() =>
    items.value
      .filter((i) => i.type === 'food')
      .map((i) => ({ label: i.detail ? `${i.name} — ${i.detail}` : i.name, value: i.id }))
  )

  const findItem = (type: DiaryItemDto['type'], id: string): DiaryItemDto | undefined =>
    items.value.find((i) => i.type === type && i.id === id)

  return { items, foodOptions, loadItems, findItem }
}
