package it.davraf.nutrizionino

import it.davraf.nutrizionino.domain.SectionPicker
import it.davraf.nutrizionino.domain.SectionRef
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.time.LocalTime

class SectionPickerTest {
    private val sections = listOf(
        SectionRef("1", "Colazione"),
        SectionRef("2", "Spuntino mattina"),
        SectionRef("3", "Pranzo"),
        SectionRef("4", "Merenda"),
        SectionRef("5", "Cena"),
    )

    private fun at(h: Int, m: Int = 0) = SectionPicker.pick(sections, LocalTime.of(h, m))?.name

    @Test fun mattina_e_colazione() = assertEquals("Colazione", at(7, 30))
    @Test fun fine_mattina_e_spuntino() = assertEquals("Spuntino mattina", at(11, 0))
    @Test fun mezzogiorno_e_pranzo() = assertEquals("Pranzo", at(13, 15))
    @Test fun pomeriggio_e_merenda() = assertEquals("Merenda", at(17, 0))
    @Test fun sera_e_cena() = assertEquals("Cena", at(20, 45))
    @Test fun notte_ripiega_su_spuntino() = assertEquals("Spuntino mattina", at(23, 30))
    @Test fun confini_inclusivi_del_limite_basso() {
        assertEquals("Colazione", at(4, 0))
        assertEquals("Pranzo", at(11, 30))
        assertEquals("Cena", at(18, 30))
    }

    @Test
    fun senza_corrispondenza_di_nome_prende_la_prima() {
        val odd = listOf(SectionRef("a", "Primo"), SectionRef("b", "Secondo"))
        assertEquals("Primo", SectionPicker.pick(odd, LocalTime.of(13, 0))?.name)
    }

    @Test fun nessuna_sezione_da_null() = assertNull(SectionPicker.pick(emptyList(), LocalTime.NOON))
}
