<template>
  <n-space vertical size="medium">
    <SectionHeader :title="isEdit ? 'Modifica ricetta' : 'Nuova ricetta'" />

    <div v-if="usageCount > 0" role="status">
      <n-alert type="info" :show-icon="true" :bordered="false">
        Usata in {{ usageCount }} {{ usageCount === 1 ? 'simulazione' : 'simulazioni' }}: {{ usageCount === 1 ? 'resta invariata' : 'restano invariate' }}.
      </n-alert>
    </div>

    <n-spin :show="isLoading">
      <n-form :model="form" :label-placement="isMobile ? 'top' : 'left'" :label-width="isMobile ? undefined : 120" :label-align="isMobile ? 'left' : 'right'">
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

      <n-divider title-placement="left">Peso</n-divider>

      <n-form :label-placement="isMobile ? 'top' : 'left'" :label-width="isMobile ? undefined : 120" :label-align="isMobile ? 'left' : 'right'">
        <n-form-item label="Peso cotto (g)" feedback="Lascia vuoto se il peso non cambia in cottura.">
          <n-space align="center">
            <n-input-number
              :value="cookedWeightGrams"
              :min="COOKED_WEIGHT_MIN"
              :max="COOKED_WEIGHT_MAX"
              :precision="WEIGHT_DECIMALS"
              :show-button="false"
              clearable
              placeholder="Facoltativo"
              :input-props="{ 'aria-label': 'Peso cotto in grammi' }"
              @update:value="onCookedWeightChange"
            />
            <n-text depth="3">Peso crudo: {{ rawWeightGrams }} g</n-text>
          </n-space>
        </n-form-item>
      </n-form>

      <div v-if="showCookedWeightWarning" role="status">
        <n-alert type="warning" :show-icon="true" :bordered="false">
          Gli ingredienti sono cambiati: ricontrolla il peso cotto.
        </n-alert>
      </div>

      <n-divider title-placement="left">Anteprima nutrienti</n-divider>

      <RecipeNutritionPreview :nutrients="nutrients" title="Valori totali (anteprima)" />
    </n-spin>

    <n-space justify="space-between" style="margin-top: 8px">
      <n-button :disabled="isLoading" @click="emit('cancel')">Annulla</n-button>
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
  NAlert, NButton, NDivider, NForm, NFormItem, NInput, NInputNumber, NSpace, NSpin, NText
} from 'naive-ui'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import { MOBILE_QUERY, useMediaQuery } from '@/core/composables/useMediaQuery'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import { WEIGHT_DECIMALS, sumIngredientGrams } from '@/modules/recipes/recipeWeight'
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

// Su smartphone le etichette stanno sopra i campi
const isMobile = useMediaQuery(MOBILE_QUERY)

const COOKED_WEIGHT_MIN = 0.01
const COOKED_WEIGHT_MAX = 9999.99

const form = ref({ name: '' })
const ingredients = ref<RecipeIngredient[]>([])
const cookedWeightGrams = ref<number | null>(null)
// Ingredienti a cui si riferisce il peso cotto: aggiornati al caricamento e a ogni modifica del campo
const weighedSignature = ref<string | null>(null)
const foodCache = new Map<string, FoodDto>()

const { nutrients } = useRecipeCalculator(ingredients)

const ingredientsSignature = (items: { foodId: string; quantityGrams: number }[]): string =>
  items
    .map((i) => `${i.foodId}:${i.quantityGrams}`)
    .sort()
    .join('|')

const currentSignature = computed(() =>
  ingredientsSignature(ingredients.value.map((i) => ({ foodId: i.food.id, quantityGrams: i.quantityGrams })))
)

const rawWeightGrams = computed(() => sumIngredientGrams(ingredients.value))

const showCookedWeightWarning = computed(
  () =>
    cookedWeightGrams.value != null &&
    weighedSignature.value !== null &&
    currentSignature.value !== weighedSignature.value
)

const onCookedWeightChange = (value: number | null) => {
  cookedWeightGrams.value = value
  weighedSignature.value = currentSignature.value
}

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
  cookedWeightGrams.value = recipe.cookedWeightGrams ?? null
  // Alimenti caricati in parallelo: servono i nutrienti per l'anteprima
  const foods = await Promise.all(recipe.ingredients.map((i) => loadFood(i.foodId)))
  ingredients.value = recipe.ingredients.map((i, index) => ({ food: foods[index]!, quantityGrams: i.quantityGrams }))
  weighedSignature.value = currentSignature.value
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
    })),
    // Sempre inviato: il PUT sostituisce tutto, null rimuove il peso cotto
    cookedWeightGrams: cookedWeightGrams.value
  })
}
</script>
