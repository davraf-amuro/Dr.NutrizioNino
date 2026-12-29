<template>
  <div class="shell">
    <a href="#contenuto" class="shell__skip">Vai al contenuto</a>

    <template v-if="user">
      <header v-if="isMobile" class="shell__topbar">
        <n-button quaternary aria-label="Apri il menu" class="shell__menu-button" @click="drawerOpen = true">
          <AppIcon name="menu" />
        </n-button>
        <span class="shell__topbar-title">Dr. NutrizioNino</span>
      </header>

      <aside v-else class="shell__sidebar" :class="{ 'shell__sidebar--collapsed': collapsed }">
        <AppNavigation :collapsed="collapsed" class="shell__navigation" />
        <button
          type="button"
          class="shell__toggle"
          :aria-label="collapsed ? 'Espandi il menu' : 'Comprimi il menu'"
          :aria-expanded="!collapsed"
          @click="toggleCollapsed"
        >
          <AppIcon :name="collapsed ? 'expand' : 'collapse'" />
          <span v-if="!collapsed">Comprimi</span>
        </button>
      </aside>

      <n-drawer v-model:show="drawerOpen" placement="left" :width="DRAWER_WIDTH" :auto-focus="false">
        <AppNavigation touch />
      </n-drawer>
    </template>

    <main id="contenuto" class="shell__content" :class="{ 'shell__content--public': !user }" tabindex="-1">
      <slot />
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { NButton, NDrawer } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'
import AppNavigation from '@/components/layout/AppNavigation.vue'
import { COMPACT_QUERY, MOBILE_QUERY, useMediaQuery } from '@/core/composables/useMediaQuery'
import { useAuth } from '@/modules/auth/composables/useAuth'

const STORAGE_KEY = 'sidebar-collapsed'
const DRAWER_WIDTH = 280

const route = useRoute()
const { user } = useAuth()
const isMobile = useMediaQuery(MOBILE_QUERY)
const isCompact = useMediaQuery(COMPACT_QUERY)

// Finché l'utente non sceglie, la barra è compressa sui tablet ed estesa sul desktop
const stored = localStorage.getItem(STORAGE_KEY)
const choice = ref<boolean | null>(stored === null ? null : stored === 'true')
const collapsed = computed(() => choice.value ?? isCompact.value)

const toggleCollapsed = () => {
  choice.value = !collapsed.value
  localStorage.setItem(STORAGE_KEY, String(choice.value))
}

const drawerOpen = ref(false)
watch([() => route.fullPath, isMobile], () => {
  drawerOpen.value = false
})
</script>

<style scoped>
.shell {
  display: flex;
  min-height: 100vh;
}

.shell__skip {
  position: fixed;
  top: var(--nutri-space-2);
  left: var(--nutri-space-2);
  z-index: 200;
  padding: var(--nutri-space-2) var(--nutri-space-4);
  border-radius: var(--nutri-radius-control);
  background: var(--c-federal);
  color: var(--c-on-federal);
  transform: translateY(-200%);
}

.shell__skip:focus {
  transform: none;
}

.shell__sidebar {
  position: sticky;
  top: 0;
  display: flex;
  flex-direction: column;
  flex-shrink: 0;
  width: 208px;
  height: 100vh;
  border-right: 1px solid var(--c-panel-line);
  background: var(--c-nutri-panel);
  transition: width var(--nutri-transition);
}

.shell__sidebar--collapsed {
  width: 60px;
}

.shell__navigation {
  flex: 1;
}

.shell__toggle {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-3);
  min-height: var(--hit-target-min);
  padding: 0 var(--nutri-space-3);
  border: 0;
  border-top: 1px solid var(--c-panel-line);
  background: none;
  color: var(--c-ink-muted);
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.shell__toggle:hover {
  color: var(--c-ink);
}

.shell__sidebar--collapsed .shell__toggle {
  justify-content: center;
}

.shell__content {
  flex: 1;
  min-width: 0;
  max-width: 1600px;
  margin-inline: auto;
  padding: var(--nutri-space-4);
}

.shell__content--public {
  max-width: none;
  padding: 0;
}

@media (max-width: 767px) {
  .shell {
    flex-direction: column;
  }

  .shell__topbar {
    position: sticky;
    top: 0;
    z-index: 100;
    display: flex;
    align-items: center;
    gap: var(--nutri-space-2);
    padding: var(--nutri-space-2);
    border-bottom: 1px solid var(--c-panel-line);
    background: var(--c-nutri-panel);
  }

  .shell__menu-button {
    min-width: var(--hit-target-min);
    min-height: var(--hit-target-min);
  }

  .shell__topbar-title {
    font-weight: 650;
  }

  .shell__content {
    width: 100%;
    margin: 0;
  }

  .shell__content:not(.shell__content--public) {
    padding: var(--nutri-space-3);
  }
}
</style>
