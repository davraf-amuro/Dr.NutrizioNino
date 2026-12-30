<template>
  <span class="nutrient-name">
    <span v-if="macro" class="nutrient-name__dot" :style="{ background: macroCssColor(macro) }" aria-hidden="true" />
    <span class="nutrient-name__text">{{ name }}</span>
  </span>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { macroCssColor, type MacroKey } from '@/core/theme/macros'
import { NUTRIENT_NAMES } from '@/modules/diary/diaryAnalysis'

// Solo energia, macronutrienti e fibre hanno un colore; gli altri nutrienti mostrano il solo nome
const MACRO_BY_NAME: Record<string, MacroKey> = {
  [NUTRIENT_NAMES.energy]: 'energy',
  [NUTRIENT_NAMES.carbs]: 'carbs',
  [NUTRIENT_NAMES.protein]: 'protein',
  [NUTRIENT_NAMES.fiber]: 'fiber',
  [NUTRIENT_NAMES.fat]: 'fat'
}

const props = defineProps<{ name: string }>()

const macro = computed<MacroKey | undefined>(() => MACRO_BY_NAME[props.name])
</script>

<style scoped>
.nutrient-name {
  display: inline-flex;
  align-items: center;
  gap: var(--nutri-space-2);
  min-width: 0;
}

.nutrient-name__dot {
  flex-shrink: 0;
  width: 10px;
  height: 10px;
  border-radius: 50%;
}

.nutrient-name__text {
  min-width: 0;
  overflow-wrap: anywhere;
}
</style>
