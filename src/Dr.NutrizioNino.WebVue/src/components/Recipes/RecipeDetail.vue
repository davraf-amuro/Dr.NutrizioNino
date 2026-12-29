<template>
  <n-space vertical size="medium">
    <SectionHeader :title="recipe.name" />

    <n-divider title-placement="left">Ingredienti</n-divider>

    <n-data-table
      :columns="ingredientColumns"
      :data="recipe.ingredients"
      :row-key="(row) => row.foodId"
      size="small"
      :single-line="false"
      :bordered="true"
      :pagination="false"
      :summary="summary"
      aria-label="Ingredienti della ricetta"
    />

    <n-divider />

    <MeasuresEditor source-type="recipe" :source-id="recipe.id" />

    <n-divider title-placement="left">Nutrienti</n-divider>

    <RecipeNutritionPreview
      :nutrients="recipe.nutrients"
      title="Valori totali della ricetta"
    />

    <n-space justify="end" style="margin-top: 8px">
      <n-button @click="emit('close')">Chiudi</n-button>
    </n-space>
  </n-space>
</template>

<script setup lang="ts">
import { NButton, NDivider, NDataTable, NSpace, type DataTableColumns } from 'naive-ui'
import type { RecipeDetailDto, RecipeDetailIngredientDto } from '@/Interfaces/recipes/RecipeDetailDto'
import { sumIngredientGrams } from '@/modules/recipes/recipeWeight'
import SectionHeader from '@/components/shared/SectionHeader.vue'
import MeasuresEditor from '@/components/Measures/MeasuresEditor.vue'
import RecipeNutritionPreview from './RecipeNutritionPreview.vue'

const props = defineProps<{ recipe: RecipeDetailDto }>()
const emit = defineEmits<{ close: [] }>()

// Totale = somma dei crudi; il peso cotto, se presente, ha una riga a parte
const summary = () => {
  const rows: Record<string, { value: string; colSpan?: number }>[] = [
    { foodName: { value: 'Totale', colSpan: 1 }, quantityGrams: { value: `${sumIngredientGrams(props.recipe.ingredients)} g` } }
  ]
  if (props.recipe.cookedWeightGrams != null) {
    rows.push({
      foodName: { value: 'Peso cotto', colSpan: 1 },
      quantityGrams: { value: `${props.recipe.cookedWeightGrams} g` }
    })
  }
  return rows
}

const ingredientColumns: DataTableColumns<RecipeDetailIngredientDto> = [
  { title: 'Alimento', key: 'foodName' },
  { title: 'Quantità (g)', key: 'quantityGrams', width: 130 }
]
</script>
