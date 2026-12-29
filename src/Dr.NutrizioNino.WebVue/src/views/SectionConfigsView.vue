<template>
  <div class="page">
    <PageHeader title="Sezioni simulazione" subtitle="I pasti della giornata usati da diario e simulazioni." />

    <!-- Form aggiungi nuova sezione -->
    <n-card title="Nuova sezione">
      <div class="add-row">
        <n-input
          v-model:value="newName"
          placeholder="Nome sezione (es. Pre-allenamento)"
          :input-props="{ 'aria-label': 'Nome della nuova sezione' }"
          :disabled="isAdding"
          @keyup.enter="handleAdd"
        />
        <n-time-picker
          v-model:formatted-value="newStartTime"
          value-format="HH:mm"
          format="HH:mm"
          clearable
          placeholder="Inizio"
          aria-label="Orario di inizio della nuova sezione"
          :disabled="isAdding"
          class="time-input"
        />
        <n-button type="primary" :loading="isAdding" :disabled="!newName.trim()" @click="handleAdd">
          Aggiungi
        </n-button>
      </div>
    </n-card>

    <n-card title="Ordine e orari">
      <!-- Lista drag & drop con azioni inline -->
      <p class="hint">
        Trascina ⠿ per riordinare · ↑↓ per accessibilità da tastiera · Salva per confermare l'ordine
      </p>
      <p class="hint">
        Orario di inizio: un pasto senza sezione va nella sezione con l'orario più vicino che non lo supera
        (prima della prima sezione si usa l'ultima, es. il pasto notturno). Senza orario la sezione non viene mai proposta.
      </p>

      <VueDraggable v-model="localItems" handle=".drag-handle" :animation="150">
        <div
          v-for="(item, index) in localItems"
          :key="item.id"
          class="section-row"
          :class="{ inactive: !item.isActive }"
        >
          <span class="drag-handle" title="Trascina per riordinare" aria-hidden="true">⠿</span>

          <!-- Nome: in modalità modifica mostra input, altrimenti testo -->
          <template v-if="editingId === item.id">
            <n-input
              v-model:value="editingName"
              size="small"
              style="flex: 1"
              @keyup.enter="handleSaveEdit(item.id)"
              @keyup.escape="cancelEdit"
            />
            <n-time-picker
              v-model:formatted-value="editingStartTime"
              value-format="HH:mm"
              format="HH:mm"
              clearable
              size="small"
              placeholder="Inizio"
              :aria-label="`Orario di inizio di ${item.name}`"
              class="time-input"
            />
            <n-space size="small" class="row-actions">
              <n-button size="small" type="primary" :aria-label="`Salva ${item.name}`" @click="handleSaveEdit(item.id)">✓</n-button>
              <n-button size="small" aria-label="Annulla la modifica" @click="cancelEdit">✕</n-button>
            </n-space>
          </template>
          <template v-else>
            <span class="item-name" :style="!item.isActive ? 'text-decoration: line-through; opacity: 0.5' : ''">
              {{ item.name }}
            </span>
            <span class="item-time">{{ item.startTime ? `dalle ${toHourMinute(item.startTime)}` : 'senza orario' }}</span>
            <n-space size="small" class="row-actions">
              <n-button size="small" :disabled="index === 0" :aria-label="`Sposta ${item.name} su`" @click="moveUp(index)">↑</n-button>
              <n-button size="small" :disabled="index === localItems.length - 1" :aria-label="`Sposta ${item.name} giù`" @click="moveDown(index)">↓</n-button>
              <n-button size="small" @click="startEdit(item)">Modifica</n-button>
              <n-button
                v-if="item.isActive"
                size="small"
                type="error"
                tertiary
                :aria-label="`Elimina ${item.name}`"
                @click="handleDelete(item.id, item.name)"
              >Elimina</n-button>
            </n-space>
          </template>
        </div>
      </VueDraggable>

      <n-space justify="end" class="order-actions">
        <n-button type="primary" :loading="isSaving" @click="handleSaveOrder">Salva ordine</n-button>
      </n-space>
    </n-card>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { NButton, NCard, NInput, NSpace, NTimePicker, useDialog, useNotification } from 'naive-ui'
import PageHeader from '@/components/shared/PageHeader.vue'
import { VueDraggable } from 'vue-draggable-plus'
import { useSectionConfigs } from '@/modules/sectionConfigs/composables/useSectionConfigs'
import type { SimulationSectionDto } from '@/Interfaces/sectionConfigs/SectionConfigDto'

const { sections, loadSectionConfigs, createSection, updateSection, deleteSection, reorderSections } = useSectionConfigs()
const notification = useNotification()
const dialog = useDialog()

const localItems = ref<SimulationSectionDto[]>([])
const newName = ref('')
const isAdding = ref(false)
const isSaving = ref(false)
const editingId = ref<string | null>(null)
const editingName = ref('')
// Orari nel formato del time picker ("HH:mm"); l'API usa "HH:mm:ss"
const newStartTime = ref<string | null>(null)
const editingStartTime = ref<string | null>(null)

const toHourMinute = (time: string) => time.slice(0, 5)
const toApiTime = (time: string | null) => (time ? `${time}:00` : null)

onMounted(async () => {
  await loadSectionConfigs()
  localItems.value = [...sections.value]
})

// ── Aggiungi ──────────────────────────────────────────────
const handleAdd = async () => {
  const name = newName.value.trim()
  if (!name) return
  isAdding.value = true
  try {
    await createSection(name, toApiTime(newStartTime.value))
    newName.value = ''
    newStartTime.value = null
    localItems.value = [...sections.value]
    notification.success({ title: 'Sezione aggiunta', duration: 2000 })
  } finally {
    isAdding.value = false
  }
}

// ── Modifica ──────────────────────────────────────────────
const startEdit = (item: SimulationSectionDto) => {
  editingId.value = item.id
  editingName.value = item.name
  editingStartTime.value = item.startTime ? toHourMinute(item.startTime) : null
}

const cancelEdit = () => {
  editingId.value = null
  editingName.value = ''
  editingStartTime.value = null
}

const handleSaveEdit = async (id: string) => {
  const name = editingName.value.trim()
  if (!name) return
  await updateSection(id, name, toApiTime(editingStartTime.value))
  localItems.value = [...sections.value]
  cancelEdit()
  notification.success({ title: 'Sezione aggiornata', duration: 2000 })
}

// ── Elimina ───────────────────────────────────────────────
const handleDelete = (id: string, name: string) => {
  dialog.warning({
    title: 'Elimina sezione',
    content: `Eliminare "${name}"? Le voci già inserite in questa sezione rimarranno visibili.`,
    positiveText: 'Elimina',
    negativeText: 'Annulla',
    onPositiveClick: async () => {
      await deleteSection(id)
      localItems.value = [...sections.value]
      notification.success({ title: 'Sezione eliminata', duration: 2000 })
    }
  })
}

// ── Riordina ──────────────────────────────────────────────
const moveUp = (index: number) => {
  if (index === 0) return
  const arr = [...localItems.value]
  ;[arr[index - 1], arr[index]] = [arr[index], arr[index - 1]]
  localItems.value = arr
}

const moveDown = (index: number) => {
  if (index === localItems.value.length - 1) return
  const arr = [...localItems.value]
  ;[arr[index], arr[index + 1]] = [arr[index + 1], arr[index]]
  localItems.value = arr
}

const handleSaveOrder = async () => {
  isSaving.value = true
  try {
    const items = localItems.value.map((item, idx) => ({ id: item.id, displayOrder: idx + 1 }))
    await reorderSections(items)
    notification.success({ title: 'Ordine salvato', duration: 2500 })
  } finally {
    isSaving.value = false
  }
}
</script>

<style scoped>
.add-row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nutri-space-2);
  align-items: center;
}

.add-row > :first-child {
  flex: 1 1 220px;
}

.hint {
  margin-bottom: var(--nutri-space-2);
  color: var(--c-ink-muted);
  font-size: 13px;
}

.order-actions {
  margin-top: var(--nutri-space-4);
}

.section-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  padding: 8px 4px;
  border-bottom: 1px solid var(--c-panel-line);
  cursor: default;
}

.drag-handle {
  cursor: grab;
  font-size: 18px;
  color: var(--c-ink-muted);
  user-select: none;
  flex-shrink: 0;
}

.drag-handle:active {
  cursor: grabbing;
}

.item-name {
  flex: 1 1 140px;
  font-size: 14px;
}

.row-actions {
  flex-shrink: 0;
}

.item-time {
  flex-shrink: 0;
  color: var(--c-ink-muted);
  font-size: 13px;
}

.time-input {
  width: 110px;
  flex-shrink: 0;
}
</style>
