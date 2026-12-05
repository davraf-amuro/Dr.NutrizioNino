package it.davraf.nutrizionino

import it.davraf.nutrizionino.data.db.DiaryEntryEntity
import it.davraf.nutrizionino.data.sync.MergeAction
import it.davraf.nutrizionino.data.sync.PullRules
import it.davraf.nutrizionino.data.sync.PushOutcomeMapper
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class SyncRulesTest {
    private fun entry(pending: Boolean) = DiaryEntryEntity(
        "id", 0L, 0, null, null, "x", 100.0, false, 0L, pending, null,
    )

    @Test
    fun esiti_positivi_tolgono_dall_outbox() {
        for (s in listOf(PushStatus.CREATED, PushStatus.UPDATED, PushStatus.DELETED)) {
            val d = PushOutcomeMapper.map(s, null)
            assertTrue(s, d.clearPending)
            assertNull(d.error)
            assertFalse(d.needsRefetch)
        }
    }

    @Test
    fun unchanged_toglie_ma_chiede_di_riscaricare() {
        val d = PushOutcomeMapper.map(PushStatus.UNCHANGED, null)
        assertTrue(d.clearPending)
        assertTrue(d.needsRefetch)
    }

    @Test
    fun rejected_toglie_dall_outbox_e_segna_l_errore() {
        val d = PushOutcomeMapper.map(PushStatus.REJECTED, "Grammi non validi")
        assertTrue(d.clearPending)
        assertEquals("Grammi non validi", d.error)
        assertTrue(PushOutcomeMapper.map(PushStatus.REJECTED, "  ").error!!.isNotBlank())
    }

    @Test
    fun esito_sconosciuto_resta_in_outbox() {
        assertFalse(PushOutcomeMapper.map("boh", null).clearPending)
        assertFalse(PushOutcomeMapper.map(null, null).clearPending)
    }

    @Test
    fun il_pull_non_sovrascrive_voci_pendenti() {
        assertEquals(MergeAction.Skip, PullRules.diary(entry(pending = true), remoteIsDeleted = false))
        // nemmeno una cancellazione remota
        assertEquals(MergeAction.Skip, PullRules.diary(entry(pending = true), remoteIsDeleted = true))
    }

    @Test
    fun il_pull_aggiorna_le_voci_non_pendenti_e_le_nuove() {
        assertEquals(MergeAction.Upsert, PullRules.diary(entry(pending = false), remoteIsDeleted = false))
        assertEquals(MergeAction.Upsert, PullRules.diary(null, remoteIsDeleted = false))
        assertEquals(MergeAction.Delete, PullRules.diary(entry(pending = false), remoteIsDeleted = true))
    }

    @Test
    fun il_pull_non_sovrascrive_ricette_pendenti() {
        assertEquals(MergeAction.Skip, PullRules.recipe(localPending = true, remoteIsDeleted = false))
        assertEquals(MergeAction.Upsert, PullRules.recipe(localPending = false, remoteIsDeleted = false))
        assertEquals(MergeAction.Upsert, PullRules.recipe(localPending = null, remoteIsDeleted = false))
        assertEquals(MergeAction.Delete, PullRules.recipe(localPending = false, remoteIsDeleted = true))
    }
}
