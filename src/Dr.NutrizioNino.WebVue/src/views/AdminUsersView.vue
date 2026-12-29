<script setup lang="ts">
import { onMounted } from 'vue'
import { NButton, useDialog, useMessage } from 'naive-ui'
import ErrorState from '@/components/shared/ErrorState.vue'
import PageHeader from '@/components/shared/PageHeader.vue'
import UsersList from '@/components/Admin/UsersList.vue'
import UserDetail from '@/components/Admin/UserDetail.vue'
import { useAdminUsers } from '@/modules/admin/composables/useAdminUsers'
import type { AdminUser } from '@/modules/admin/api/admin.api'

const {
  users,
  selectedUser,
  isEditing,
  formMode,
  isLoading,
  errorMessage,
  loadUsers,
  startCreateUser,
  startEditUser,
  cancelEdit,
  submitCreate,
  submitUpdate,
  removeUser
} = useAdminUsers()

const message = useMessage()
const dialog = useDialog()

const handleDeleteUser = async (user: AdminUser) => {
  dialog.warning({
    title: 'Conferma eliminazione',
    content: `Eliminare l'utente "${user.userName}"?`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: () => removeUser(user)
  })
}

onMounted(async () => {
  await loadUsers()
})
</script>

<template>
  <div class="page">
    <PageHeader title="Gestione Utenti" subtitle="Gli account che accedono all'applicazione.">
      <template #actions>
        <n-button
          v-if="!isEditing"
          type="primary"
          @click="startCreateUser"
          :loading="isLoading"
        >
          Nuovo utente
        </n-button>
      </template>
    </PageHeader>

    <ErrorState v-if="errorMessage" :message="errorMessage" />

    <UsersList
      v-if="!isEditing"
      :users="users"
      @edit="startEditUser"
      @delete="handleDeleteUser"
    />

    <UserDetail
      v-else
      :mode="formMode"
      :user="selectedUser"
      :is-submitting="isLoading"
      @create="submitCreate"
      @update="submitUpdate"
      @cancel="cancelEdit"
    />
  </div>
</template>
