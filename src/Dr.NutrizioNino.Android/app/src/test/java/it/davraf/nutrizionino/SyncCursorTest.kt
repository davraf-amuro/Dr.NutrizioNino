package it.davraf.nutrizionino

import it.davraf.nutrizionino.data.remote.PageDto
import it.davraf.nutrizionino.data.sync.PagePuller
import it.davraf.nutrizionino.data.sync.Timestamps
import kotlinx.coroutines.runBlocking
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test

class SyncCursorTest {
    private fun page(items: List<Int>, next: String?, time: String) =
        PageDto(items = items, hasMore = next != null, nextCursor = next, serverTime = time)

    @Test
    fun segue_i_cursori_e_salva_since_della_prima_pagina_solo_alla_fine() = runBlocking {
        val pages = mapOf<String?, PageDto<Int>>(
            null to page(listOf(1, 2), "c1", "T0"),
            "c1" to page(listOf(3), "c2", "T1"),
            "c2" to page(listOf(4), null, "T2"),
        )
        val requests = mutableListOf<Pair<String?, String?>>()
        val applied = mutableListOf<Int>()
        val saved = mutableListOf<String>()
        val read = PagePuller.pull(
            since = "S",
            fetch = { since, cursor ->
                requests += since to cursor
                assertTrue("since non salvato prima della fine", saved.isEmpty())
                pages.getValue(cursor)
            },
            apply = { applied += it },
            saveSince = { saved += it },
        )
        assertEquals(3, read)
        assertEquals(listOf("S" to null, "S" to "c1", "S" to "c2"), requests)
        assertEquals(listOf(1, 2, 3, 4), applied)
        assertEquals(listOf("T0"), saved)
    }

    @Test
    fun se_una_pagina_fallisce_since_non_avanza() = runBlocking {
        val saved = mutableListOf<String>()
        try {
            PagePuller.pull<Int>(
                since = null,
                fetch = { _, cursor -> if (cursor == null) page(listOf(1), "c1", "T0") else throw IllegalStateException("boom") },
                apply = {},
                saveSince = { saved += it },
            )
            fail("atteso errore")
        } catch (_: IllegalStateException) {
        }
        assertTrue(saved.isEmpty())
    }

    @Test
    fun hasMore_senza_cursore_fa_fallire_il_giro() = runBlocking {
        val saved = mutableListOf<String>()
        try {
            PagePuller.pull(
                since = null,
                fetch = { _, _ -> PageDto(items = listOf(1), hasMore = true, nextCursor = null, serverTime = "T") },
                apply = {},
                saveSince = { saved += it },
            )
            fail("atteso errore")
        } catch (_: IllegalStateException) {
        }
        assertTrue(saved.isEmpty())
    }

    @Test
    fun pagina_unica_senza_cursore() = runBlocking {
        val cursors = mutableListOf<String?>()
        PagePuller.pull(null, { _, c -> cursors += c; page(emptyList<Int>(), null, "T") }, {}, {})
        assertEquals(listOf<String?>(null), cursors)
        assertNull(cursors.first())
    }

    @Test
    fun modified_at_non_torna_mai_indietro() {
        assertEquals(1000L, Timestamps.nextModified(1000L, null))
        assertEquals(1000L, Timestamps.nextModified(1000L, 500L))
        assertEquals(1001L, Timestamps.nextModified(1000L, 1000L))
        assertEquals(5001L, Timestamps.nextModified(1000L, 5000L))
    }
}
