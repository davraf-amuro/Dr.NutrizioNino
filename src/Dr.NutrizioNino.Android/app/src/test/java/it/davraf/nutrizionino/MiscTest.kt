package it.davraf.nutrizionino

import it.davraf.nutrizionino.data.remote.BaseUrl
import it.davraf.nutrizionino.data.sync.Timestamps
import it.davraf.nutrizionino.domain.DiaryGrouping
import it.davraf.nutrizionino.domain.DiaryItem
import it.davraf.nutrizionino.domain.SectionRef
import org.junit.Assert.assertEquals
import org.junit.Test

class MiscTest {
    private fun item(id: String, section: String?, kcal: Double?, at: Long = 0L) =
        DiaryItem(id, section, at, id, 100.0, kcal, kcal == null, false, null)

    @Test
    fun raggruppa_per_sezione_nell_ordine_del_server_e_somma_le_kcal() {
        val sections = listOf(SectionRef("c", "Colazione"), SectionRef("p", "Pranzo"))
        val groups = DiaryGrouping.group(
            listOf(item("a", "p", 300.0, 2), item("b", "c", 100.0, 1), item("c", "p", null, 3), item("d", "ignota", 50.0, 4)),
            sections,
        )
        assertEquals(listOf("Colazione", "Pranzo", DiaryGrouping.NO_SECTION_NAME), groups.map { it.sectionName })
        assertEquals(300.0, groups[1].kcal, 0.0)
        assertEquals(450.0, DiaryGrouping.totalKcal(groups.flatMap { it.items }), 0.0)
    }

    @Test
    fun normalizza_l_indirizzo() {
        assertEquals("http://192.168.1.10:5000", BaseUrl.normalize(" 192.168.1.10:5000/ "))
        assertEquals("https://pc.local", BaseUrl.normalize("https://pc.local/"))
        assertEquals("", BaseUrl.normalize("  "))
    }

    @Test
    fun legge_le_date_del_contratto() {
        assertEquals(Timestamps.parseUtcMillis("2026-12-04T10:00:00Z"), Timestamps.parseUtcMillis("2026-12-04T10:00:00"))
        val (millis, offset) = Timestamps.parseOffset("2026-12-04T12:30:00+01:00")
        assertEquals(3600, offset)
        assertEquals("2026-12-04T12:30:00+01:00", Timestamps.formatOffset(millis, offset))
        assertEquals("2026-12-04T10:00:00Z", Timestamps.formatUtc(Timestamps.parseUtcMillis("2026-12-04T10:00:00Z")))
    }
}
