<template>
  <fieldset class="activity">
    <legend class="activity__question">Com'è la tua settimana tipo, allenamenti compresi?</legend>

    <n-radio-group v-model:value="value" name="livello-attivita" class="activity__group">
      <n-radio v-for="level in ACTIVITY_LEVELS" :key="level.value" :value="level.value" class="activity__option">
        <strong>{{ level.label }}</strong>
        <span class="activity__text">{{ level.description }} {{ level.example }}</span>
      </n-radio>
    </n-radio-group>

    <p class="activity__hint">In dubbio tra due? Scegli il più basso.</p>
    <n-alert v-if="previousLabel" type="info" :show-icon="true" :bordered="false">
      Avevi scelto «{{ previousLabel }}». Ora il livello comprende gli allenamenti: rileggi le descrizioni e confermalo.
    </n-alert>
  </fieldset>
</template>

<script setup lang="ts">
import { NAlert, NRadio, NRadioGroup } from 'naive-ui'
import { ACTIVITY_LEVELS } from '@/modules/userProfile/activityLevels'

const value = defineModel<string | null>('value', { required: true })

/** Livello scelto prima delle nuove descrizioni, da riconfermare. */
defineProps<{ previousLabel?: string | null }>()
</script>

<style scoped>
.activity {
  margin: 0 0 var(--nutri-space-4);
  padding: 0;
  border: 0;
}

.activity__question {
  margin-bottom: var(--nutri-space-2);
  padding: 0;
}

.activity__group {
  display: grid;
  gap: var(--nutri-space-2);
}

.activity__option {
  align-items: flex-start;
}

.activity__text {
  display: block;
  color: var(--c-ink-muted);
  font-size: 13px;
  white-space: normal;
}

.activity__hint {
  margin: var(--nutri-space-2) 0;
  color: var(--c-ink-muted);
  font-size: 13px;
}
</style>
