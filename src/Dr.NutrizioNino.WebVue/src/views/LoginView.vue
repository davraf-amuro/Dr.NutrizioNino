<script setup lang="ts">
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuth } from '@/modules/auth/composables/useAuth'
import { ApiError } from '@/core/http/ApiError'
import { NCard, NForm, NFormItem, NInput, NButton, NAlert } from 'naive-ui'
import AppIcon from '@/components/shared/AppIcon.vue'

// Pagina isolata: la scheda resta più ariosa di quelle dell'app
const CARD_SPACING = { paddingMedium: '19px 24px 20px' }

const router = useRouter()
const route = useRoute()
const { login } = useAuth()

const userName = ref('')
const password = ref('')
const errorMessage = ref<string | null>(null)
const isLoading = ref(false)

const sessionExpired = route.query.reason === 'session_expired'

async function handleSubmit() {
  errorMessage.value = null
  isLoading.value = true
  try {
    await login(userName.value, password.value)
    const redirect = (route.query.redirect as string | undefined) ?? '/'
    await router.push(redirect)
  } catch (e) {
    errorMessage.value = e instanceof ApiError ? e.message : 'Credenziali non valide.'
  } finally {
    isLoading.value = false
  }
}
</script>

<template>
  <div class="login-page">
    <div class="login-page__brand">
      <span class="login-page__logo"><AppIcon name="food" :size="32" /></span>
      <h1 class="login-page__title">Dr. NutrizioNino</h1>
      <p class="login-page__subtitle">Diario alimentare e analisi nutrizionale</p>
    </div>
    <NCard title="Accesso" :theme-overrides="CARD_SPACING" class="login-page__card">
      <NAlert v-if="sessionExpired" type="warning" class="login-page__alert">
        Sessione scaduta. Effettua nuovamente il login.
      </NAlert>
      <NForm @submit.prevent="handleSubmit" autocomplete="on">
        <NFormItem label="Nome utente" :label-props="{ for: 'username' }">
          <NInput
            v-model:value="userName"
            placeholder="Inserisci il nome utente"
            :input-props="{ id: 'username', autocomplete: 'username' }"
            :disabled="isLoading"
          />
        </NFormItem>
        <NFormItem label="Password" :label-props="{ for: 'password' }">
          <NInput
            v-model:value="password"
            type="password"
            show-password-on="click"
            placeholder="Inserisci la password"
            :input-props="{ id: 'password', autocomplete: 'current-password' }"
            :disabled="isLoading"
          />
        </NFormItem>
        <NAlert v-if="errorMessage" type="error" class="login-page__alert" role="alert">
          {{ errorMessage }}
        </NAlert>
        <NButton
          type="primary"
          attr-type="submit"
          block
          :loading="isLoading"
        >
          Accedi
        </NButton>
      </NForm>
    </NCard>
  </div>
</template>

<style scoped>
.login-page {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: var(--nutri-space-5);
  min-height: 100vh;
  padding: var(--nutri-space-5);
}

.login-page__brand {
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
}

.login-page__logo {
  display: grid;
  place-items: center;
  width: 60px;
  height: 60px;
  margin-bottom: var(--nutri-space-3);
  border-radius: var(--nutri-radius-card);
  background: var(--c-federal);
  color: var(--c-on-federal);
}

.login-page__title {
  font-size: 26px;
  font-weight: 650;
  line-height: 1.25;
}

.login-page__subtitle {
  color: var(--c-ink-muted);
  font-size: 14px;
}

.login-page__card {
  width: 100%;
  max-width: 400px;
}

.login-page__alert {
  margin-bottom: var(--nutri-space-4);
}
</style>
