<template>
  <n-space vertical size="large" class="recipes-page">
    <n-card title="Ricette" size="large">
      <template #header-extra>
        <n-button v-if="!isCreating && !recipeDetail && !editingRecipe" type="primary" :loading="isLoading" @click="startCreate">
          Nuova ricetta
        </n-button>
      </template>

      <n-space vertical size="medium">
        <n-alert v-if="errorMessage" type="error" :show-icon="true" :bordered="false">
          {{ errorMessage }}
        </n-alert>

        <RecipesList
          v-if="!isCreating && !recipeDetail && !editingRecipe"
          v-model:query="searchQuery"
          :recipes="recipes"
          :page="page"
          :item-count="totalCount"
          :is-loading="isLoading"
          @search="searchRecipes"
          @update:page="loadRecipesPage"
          @detail="handleViewRecipe"
          @edit="startEdit"
          @clone="handleCloneRecipe"
          @delete="handleDeleteRecipe"
        />

        <RecipeBuilder
          v-if="isCreating"
          :available-foods="availableFoods"
          :is-loading="isLoading"
          @cancel="cancelCreate"
          @save="completeRecipe"
        />

        <RecipeBuilder
          v-if="editingRecipe"
          :key="editingRecipe.id"
          :available-foods="availableFoods"
          :is-loading="isLoading"
          :initial-recipe="editingRecipe"
          @cancel="cancelEdit"
          @save="handleSaveEdit"
        />

        <n-spin v-if="recipeDetail === null && isLoading" :show="true" />

        <RecipeDetail
          v-if="recipeDetail"
          :recipe="recipeDetail"
          @close="closeDetail"
        />
      </n-space>
    </n-card>
  </n-space>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { NAlert, NButton, NCard, NSpace, NSpin, useDialog, useMessage } from 'naive-ui'
import RecipesList from '@/components/Recipes/RecipesList.vue'
import RecipeBuilder from '@/components/Recipes/RecipeBuilder.vue'
import RecipeDetail from '@/components/Recipes/RecipeDetail.vue'
import { useRecipes } from '@/modules/recipes/composables/useRecipes'
import type { FoodDashboardDto } from '@/Interfaces/foods/FoodDashboardDto'
import type { CreateRecipeRequest } from '@/modules/recipes/api/recipes.api'

const {
  recipes,
  availableFoods,
  isCreating,
  recipeDetail,
  editingRecipe,
  isLoading,
  errorMessage,
  searchQuery,
  page,
  totalCount,
  loadRecipesPage,
  searchRecipes,
  loadAvailableFoods,
  startCreate,
  cancelCreate,
  completeRecipe,
  removeRecipe,
  startEdit,
  cancelEdit,
  saveEdit,
  duplicateRecipe,
  viewRecipe,
  closeDetail
} = useRecipes()

const dialog = useDialog()
const message = useMessage()

const handleSaveEdit = async (dto: CreateRecipeRequest) => {
  if (await saveEdit(dto)) message.success(`Ricetta "${dto.name}" aggiornata`)
}

const handleCloneRecipe = async (recipe: FoodDashboardDto) => {
  const copy = await duplicateRecipe(recipe)
  if (copy) message.success(`Creata "${copy.name}": ora puoi modificarla`)
}

const handleViewRecipe = async (recipe: FoodDashboardDto) => {
  await viewRecipe(recipe)
}

const handleDeleteRecipe = (recipe: FoodDashboardDto) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare la ricetta "${recipe.name}"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => removeRecipe(recipe)
  })
}

onMounted(async () => {
  // Prima pagina delle ricette (paginata dal backend) e alimenti per il builder
  await Promise.all([loadRecipesPage(1), loadAvailableFoods()])
})
</script>

<style scoped>
.recipes-page {
  width: 100%;
}
</style>
