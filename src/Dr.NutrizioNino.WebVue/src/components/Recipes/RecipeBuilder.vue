<template>
  <n-space vertical size="medium">
    <n-h3 style="margin: 0">{{ isEdit ? 'Modifica ricetta' : 'Nuova ricetta' }}</n-h3>

    <div v-if="usageCount > 0" role="status">
      <n-alert type="info" :show-icon="true" :bordered="false">
        Usata in {{ usageCount }} {{ usageCount === 1 ? 'simulazione' : 'simulazioni' }}: {{ usageCount === 1 ? 'resta invariata' : 'restano invariate' }}.
      </n-alert>
    </div>

    <n-spin :show="isLoading">
      <n-form :model="form" label-placement="left" label-width="120" label-align="right">
        <n-form-item label="Nome ricetta" path="name" :rule="{ required: true, min: 3, message: 'Nome obbligatorio (min 3 caratteri)', trigger: 'blur' }">
          <n-input v-model:value="form.name" :maxlength="50" placeholder="Inserisci il nome della ricetta" />
        </n-form-item>
      </n-form>

      <n-divider title-placement="left">Ingredienti</n-divider>

      <RecipeIngredientList
        :ingredients="ingredients"
        :available-foods="availableFoods"
        :is-loading="isLoading"
        @add-food="onAddFood"
        @update-quantity="onUpdateQuantity"
        @remove="onRemoveIngredient"
      />

      <n-divider title-placement="left">Anteprima nutrienti</n-divider>

      <RecipeNutritionPreview :nutrients="nutrients" title="Valori totali (anteprima)" />
    </n-spin>

    <n-space justify="space-between" style="margin-top: 8px">
      <n-button type="error" :disabled="isLoading" @click="emit('cancel')">Annulla</n-button>
      <n-button
        type="primary"
        :loading="isLoading"
        :disabled="!canSave"
        @click="handleSave"
      >{{ isEdit ? 'Salva modifiche' : 'Salva ricetta' }}</n-button>
    </n-space>
  </n-space>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import {
  NAlert, NButton, NDivider, NForm, NFormItem, NH3, NInput, NSpace, NSpin
} from 'naive-ui'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import type { FoodDto } from '@/Interfaces/foods/FoodDto'
import { getFoodById } from '@/modules/foods/api/foods.api'
import { useRecipeCalculator, type RecipeIngredient } from '@/core/composables/useRecipeCalculator'
import RecipeIngredientList from './RecipeIngredientList.vue'
import RecipeNutritionPreview from './RecipeNutritionPreview.vue'
import type { CreateRecipeRequest } from '@/modules/recipes/api/recipes.api'
import type { RecipeDetailDto } from '@/Interfaces/recipes/RecipeDetailDto'

const props = defineProps<{
  availableFoods: FoodDashboardDto[]
  isLoading?: boolean
  /** Ricetta da modificare: se presente il form parte precompilato. */
  initialRecipe?: RecipeDetailDto | null
}>()

const emit = defineEmits<{
  cancel: []
  save: [dto: CreateRecipeRequest]
}>()

const form = ref({ name: '' })
const ingredients = ref<RecipeIngredient[]>([])
const foodCache = new Map<string, FoodDto>()

const { nutrients } = useRecipeCalculator(ingredients)

const isEdit = computed(() => !!props.initialRecipe)
const usageCount = computed(() => props.initialRecipe?.usageCount ?? 0)

const loadFood = async (foodId: string): Promise<FoodDto> => {
  let food = foodCache.get(foodId)
  if (!food) {
    food = await getFoodById(foodId)
    foodCache.set(foodId, food)
  }
  return food
}

onMounted(async () => {
  const recipe = props.initialRecipe
  if (!recipe) return
  form.value.name = recipe.name
  // Alimenti caricati in parallelo: servono i nutrienti per l'anteprima
  const foods = await Promise.all(recipe.ingredients.map((i) => loadFood(i.foodId)))
  ingredients.value = recipe.ingredients.map((i, index) => ({ food: foods[index]!, quantityGrams: i.quantityGrams }))
})

const canSave = computed(
  () => form.value.name.trim().length >= 3 && ingredients.value.length > 0
)

const onAddFood = async (foodId: string) => {
  if (ingredients.value.some((i) => i.food.id === foodId)) return
  const food = await loadFood(foodId)
  ingredients.value.push({ food, quantityGrams: 100 })
}

const onUpdateQuantity = (foodId: string, quantity: number) => {
  const item = ingredients.value.find((i) => i.food.id === foodId)
  if (item) item.quantityGrams = quantity
}

const onRemoveIngredient = (foodId: string) => {
  ingredients.value = ingredients.value.filter((i) => i.food.id !== foodId)
}

const handleSave = () => {
  emit('save', {
    name: form.value.name.trim(),
    ingredients: ingredients.value.map((i) => ({
      foodId: i.food.id,
      quantityGrams: i.quantityGrams
    }))
  })
}
</script>
