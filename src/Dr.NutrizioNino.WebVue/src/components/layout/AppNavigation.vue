<template>
  <div class="navigation" :class="{ 'navigation--collapsed': collapsed }">
    <RouterLink to="/dashboard" class="navigation__brand" aria-label="Dr. NutrizioNino, vai alla dashboard">
      <span class="navigation__logo"><AppIcon name="food" :size="22" /></span>
      <span v-if="!collapsed" class="navigation__name">Dr. NutrizioNino</span>
    </RouterLink>

    <nav class="navigation__menu" aria-label="Menu principale">
      <n-menu
        :options="menuOptions"
        :value="activeKey"
        v-model:expanded-keys="expandedKeys"
        :collapsed="collapsed"
        :collapsed-width="COLLAPSED_MENU_WIDTH"
        :style="collapsed ? { width: `${COLLAPSED_MENU_WIDTH}px` } : undefined"
        :root-indent="12"
        :indent="32"
        :theme-overrides="touch ? TOUCH_MENU : undefined"
      />
    </nav>

    <RouterLink
      v-if="user"
      to="/profile"
      class="navigation__user"
      :aria-label="`Profilo di ${user.userName}`"
      :title="collapsed ? user.userName : undefined"
    >
      <AppIcon name="user" />
      <span v-if="!collapsed" class="navigation__user-name">{{ user.userName }}</span>
    </RouterLink>
  </div>
</template>

<script setup lang="ts">
import { computed, h, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { NMenu, type MenuOption } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'
import {
  ISSUES_PATH,
  NAVIGATION,
  activeNavigationKey,
  type NavigationItem
} from '@/components/layout/navigation'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { useOpenIssueCounts } from '@/modules/foodIssues/composables/useOpenIssueCounts'

const COLLAPSED_MENU_WIDTH = 52
// Nel cassetto dello smartphone le voci si toccano col dito
const TOUCH_MENU = { itemHeight: 'var(--hit-target-min)' }

const props = defineProps<{ collapsed?: boolean; touch?: boolean }>()

const route = useRoute()
const { isAdmin, user } = useAuth()
const { totalOpen } = useOpenIssueCounts()

const activeKey = computed(() => activeNavigationKey(route.path))

// Il gruppo che contiene la pagina corrente parte aperto
const expandedKeys = ref<string[]>(
  NAVIGATION.filter((item) =>
    item.children?.some((child) => child.key === activeKey.value)
  ).map((item) => item.key)
)

const labelOf = (item: NavigationItem): string =>
  item.key === ISSUES_PATH && totalOpen.value > 0 ? `${item.label} (${totalOpen.value})` : item.label

const openWithKeyboard = (event: KeyboardEvent) => {
  if (event.key !== 'Enter' && event.key !== ' ') return
  event.preventDefault()
  ;(event.currentTarget as HTMLElement).click()
}

// NMenu non rende i gruppi raggiungibili con Tab: il click risale alla voce, che apre o chiude.
// A barra compressa il gruppo si apre solo al passaggio del mouse, quindi resta fuori dal Tab.
const groupLabel = (item: NavigationItem) =>
  h(
    'span',
    {
      role: 'button',
      class: 'navigation__group',
      tabindex: props.collapsed ? -1 : 0,
      'aria-expanded': expandedKeys.value.includes(item.key),
      onKeydown: openWithKeyboard
    },
    item.label
  )

const toOption = (item: NavigationItem): MenuOption => ({
  key: item.key,
  label: item.children
    ? () => groupLabel(item)
    : () => h(RouterLink, { to: item.key }, { default: () => labelOf(item) }),
  icon: item.icon ? () => h(AppIcon, { name: item.icon as NonNullable<typeof item.icon> }) : undefined,
  children: item.children?.map(toOption)
})

const menuOptions = computed<MenuOption[]>(() =>
  NAVIGATION.filter((item) => !item.adminOnly || isAdmin.value).map(toOption)
)
</script>

<style scoped>
.navigation {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
}

.navigation__brand,
.navigation__user {
  display: flex;
  align-items: center;
  gap: var(--nutri-space-3);
  min-height: var(--hit-target-min);
  padding: var(--nutri-space-3);
  color: var(--c-ink);
  text-decoration: none;
}

.navigation__logo {
  display: grid;
  flex-shrink: 0;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: var(--nutri-radius-control);
  background: var(--c-federal);
  color: var(--c-on-federal);
}

.navigation__name {
  font-size: 17px;
  font-weight: 650;
  white-space: nowrap;
}

.navigation__menu {
  flex: 1;
  min-height: 0;
  overflow: hidden auto;
}

/* NMenu toglie l'outline ai link: l'anello va sulla voce, visibile anche a barra compressa */
.navigation__menu :deep(.n-menu-item-content:has(:focus-visible)::before) {
  outline: var(--focus-ring-width) solid var(--c-federal);
  outline-offset: calc(-1 * var(--focus-ring-width));
}

.navigation__menu :deep(.navigation__group:focus-visible) {
  outline: none;
}

.navigation__user {
  border-top: 1px solid var(--c-panel-line);
  color: var(--c-ink-muted);
}

.navigation__user:hover {
  color: var(--c-ink);
}

.navigation__user-name {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.navigation--collapsed .navigation__brand,
.navigation--collapsed .navigation__user {
  justify-content: center;
  padding-inline: 0;
}

.navigation--collapsed .navigation__menu {
  align-self: center;
}
</style>
